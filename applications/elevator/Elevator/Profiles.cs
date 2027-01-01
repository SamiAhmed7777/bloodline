using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Tomlyn;
using Tomlyn.Model;

namespace Elevator;

internal sealed record Profile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "";
    public string RustDeskId { get; init; } = "";
    public string SuggestedHost { get; init; } = "";
    public bool Favorite { get; init; }
    public string Address { get; init; } = "";
    public string UserName { get; init; } = "";
    public string Gateway { get; init; } = "";
    public bool FullScreen { get; init; }
    public bool MultiMonitor { get; init; }
    public bool Clipboard { get; init; }
    public bool Drives { get; init; }
    public bool Printers { get; init; }
    public bool Audio { get; init; } = true;
    public bool Mic { get; init; }
    public int Width { get; init; } = 1280;
    public int Height { get; init; } = 800;
}

internal sealed record ImportResult(IReadOnlyList<Profile> Profiles, int Skipped, bool Found);

internal static class RustDeskImport
{
    // Only the current user's saved connection metadata. Do not load account/address-book
    // credentials, authentication settings, or copy original TOML files.
    public static ImportResult Read(string config)
    {
        var peers = Path.Combine(config, "peers");
        var local = Path.Combine(config, "RustDesk_local.toml");
        if (!Directory.Exists(config)) return new([], 0, false);
        if ((File.GetAttributes(config) & FileAttributes.ReparsePoint) != 0) return new([], 1, false);
        var result = new Dictionary<string, Profile>(StringComparer.Ordinal);
        int skipped = 0;
        if (Directory.Exists(peers) && (File.GetAttributes(peers) & FileAttributes.ReparsePoint) == 0)
        {
            foreach (var path in Directory.EnumerateFiles(peers, "*.toml", SearchOption.TopDirectoryOnly).Take(5001))
            {
                if (result.Count >= 5000) { skipped++; break; }
                try
                {
                    var id = DecodeId(Path.GetFileNameWithoutExtension(path));
                    if (id is null) { skipped++; continue; }
                    var table = ReadTable(path);
                    var alias = ReadField(table, "options", "alias");
                    var host = ReadField(table, "info", "hostname");
                    result.TryAdd(id, new Profile
                    {
                        RustDeskId = id, SuggestedHost = host,
                        Name = alias.Length > 0 ? alias : host.Length > 0 ? host : id
                    });
                }
                catch (Exception) { skipped++; } // Do not expose parse messages or source contents.
            }
        }
        if (File.Exists(local))
        {
            try
            {
                var table = ReadTable(local);
                if (table.TryGetValue("fav", out var items) && items is TomlArray favorites)
                    foreach (var item in favorites.Take(5000))
                    {
                        if (item is not string id || !ValidId(id)) { skipped++; continue; }
                        if (result.TryGetValue(id, out var p)) result[id] = p with { Favorite = true };
                        else if (result.Count < 5000) result[id] = new Profile { Name = id, RustDeskId = id, Favorite = true };
                    }
            }
            catch (Exception) { skipped++; }
        }
        return new(result.Values.OrderByDescending(p => p.Favorite).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray(), skipped, true);
    }
    private static TomlTable ReadTable(string path)
    {
        var info = new FileInfo(path);
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.Length > 1024 * 1024)
            throw new InvalidDataException("Unsupported configuration file.");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length > 1024 * 1024) throw new InvalidDataException("Oversized configuration file.");
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return Toml.ToModel(reader.ReadToEnd());
    }
    private static string ReadField(TomlTable table, string section, string key)
    {
        if (table.TryGetValue(section, out var v) && v is TomlTable sub && sub.TryGetValue(key, out var val) && val is string s)
            return CleanText(s);
        return "";
    }
    private static string CleanText(string s) => new(s.Trim().Where(c => !char.IsControl(c)).Take(160).ToArray());
    private static bool ValidId(string s) => s.Length is > 0 and <= 256 && !s.Any(char.IsControl);
    private static string? DecodeId(string stem)
    {
        if (stem.StartsWith("base64_", StringComparison.Ordinal))
        {
            try { stem = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(stem[7..])); }
            catch (Exception) { return null; }
        }
        return ValidId(stem) ? stem : null;
    }
    public static int Merge(List<Profile> saved, IEnumerable<Profile> incoming)
    {
        int added = 0;
        var identities = saved.Where(p => p.RustDeskId.Length > 0).ToDictionary(p => p.RustDeskId, StringComparer.Ordinal);
        foreach (var p in incoming)
        {
            if (identities.TryGetValue(p.RustDeskId, out var old))
            {
                var index = saved.FindIndex(x => x.Id == old.Id);
                var update = old with { Favorite = p.Favorite, SuggestedHost = p.SuggestedHost.Length > 0 ? p.SuggestedHost : old.SuggestedHost };
                saved[index] = update;
                identities[p.RustDeskId] = update;
            }
            else { saved.Add(p); identities.Add(p.RustDeskId, p); added++; }
        }
        return added;
    }
}

internal static class Rdp
{
    public static bool ValidAddress(string input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Length > 300 || input.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return false;
        string host = input, port = "";
        if (input.StartsWith("[", StringComparison.Ordinal))
        {
            int close = input.IndexOf(']');
            if (close < 0) return false;
            host = input[1..close];
            var tail = input[(close+1)..];
            if (tail.Length > 0)
            {
                if (!tail.StartsWith(':') || tail.Length == 1) return false;
                port = tail[1..];
            }
            return IPAddress.TryParse(host, out var ip) && ip.AddressFamily == AddressFamily.InterNetworkV6 && ValidPort(port);
        }
        var colon = input.IndexOf(':');
        if (colon >= 0) { host = input[..colon]; port = input[(colon+1)..]; if (port.Length == 0) return false; }
        if (!ValidPort(port) || host.Length == 0 || host.Length > 253 || host.All(char.IsDigit)) return false;
        if (IPAddress.TryParse(host, out var parsed))
            return parsed.AddressFamily == AddressFamily.InterNetwork && host.Split('.').Length == 4;
        if (host.All(c => char.IsDigit(c) || c == '.')) return false;
        return host.TrimEnd('.').Split('.').All(label => label.Length is > 0 and <= 63 &&
            char.IsAsciiLetterOrDigit(label[0]) && char.IsAsciiLetterOrDigit(label[^1]) &&
            label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) && !host.EndsWith("..", StringComparison.Ordinal);
    }
    private static bool ValidPort(string p) => p.Length == 0 || (p.All(char.IsAsciiDigit) && int.TryParse(p, out var n) && n is >= 1 and <= 65535);
    public static bool SafeField(string s) => s.Length <= 200 && !s.Any(char.IsControl);
    public static string Build(Profile p)
    {
        if (!ValidAddress(p.Address) || (p.Gateway.Length > 0 && !ValidAddress(p.Gateway)) || !SafeField(p.UserName))
            throw new ArgumentException("Enter a valid RDP host, gateway, and username.");
        if (p.Width is < 640 or > 7680 || p.Height is < 480 or > 4320)
            throw new ArgumentException("Unsupported desktop size.");
        var lines = new List<string> {
            "full address:s:" + p.Address,
            "screen mode id:i:" + (p.FullScreen || p.MultiMonitor ? 2 : 1),
            "use multimon:i:" + Bit(p.MultiMonitor),
            "desktopwidth:i:" + p.Width, "desktopheight:i:" + p.Height,
            "smart sizing:i:1", "session bpp:i:32",
            "authentication level:i:1", "enablecredsspsupport:i:1",
            "prompt for credentials:i:1", "prompt for credentials on client:i:1",
            "redirectclipboard:i:" + Bit(p.Clipboard), "redirectprinters:i:" + Bit(p.Printers),
            "drivestoredirect:s:" + (p.Drives ? "*" : ""),
            "redirectcomports:i:0", "redirectsmartcards:i:0",
            "audiomode:i:" + (p.Audio ? 0 : 2), "audiocapturemode:i:" + Bit(p.Mic),
            "autoreconnection enabled:i:1"
        };
        if (p.UserName.Length > 0) lines.Add("username:s:" + p.UserName);
        if (p.Gateway.Length > 0) { lines.Add("gatewayhostname:s:" + p.Gateway); lines.Add("gatewayusagemethod:i:1"); }
        else lines.Add("gatewayusagemethod:i:0");
        return string.Join("\r\n", lines) + "\r\n";
    }
    private static int Bit(bool b) => b ? 1 : 0;
}

internal static class ProfileStore
{
    public static List<Profile> Load(string path)
    {
        if (!File.Exists(path)) return [];
        if (new FileInfo(path).Length > 8 * 1024 * 1024) throw new InvalidDataException("Profile file is too large.");
        var list = JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(path)) ?? throw new InvalidDataException("Invalid profile file.");
        if (list.Count > 10000 || list.Any(p => p is null || p.Id == Guid.Empty || p.Name is null ||
            p.RustDeskId is null || p.SuggestedHost is null || p.Address is null || p.UserName is null || p.Gateway is null) ||
            list.Select(p => p.Id).Distinct().Count() != list.Count ||
            list.Where(p => p.RustDeskId.Length > 0).Select(p => p.RustDeskId).Distinct(StringComparer.Ordinal).Count() != list.Count(p => p.RustDeskId.Length > 0))
            throw new InvalidDataException("Profile file contains invalid or duplicate entries.");
        return list;
    }
    public static void Save(string path, List<Profile> profiles)
    {
        var dir = Path.GetDirectoryName(path) ?? throw new ArgumentException("No parent directory.");
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(profiles, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}
