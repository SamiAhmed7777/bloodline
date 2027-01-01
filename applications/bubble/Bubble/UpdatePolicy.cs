using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bubble;

internal sealed record UpdateTarget(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("target_name")] string Name,
    [property: JsonPropertyName("length")] long Length,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("product")] string Product,
    [property: JsonPropertyName("channel")] string Channel,
    [property: JsonPropertyName("platform")] string Platform,
    [property: JsonPropertyName("package")] string Package);

internal static class UpdatePolicy
{
    public const string Product = "bubble", Channel = "preview", Platform = "windows-x64", Package = "portable-zip";
    public const long MaxBytes = 512L * 1024 * 1024;
    public static Version ParseVersion(string v)
    {
        var parts = v.Split('.');
        if (parts.Length != 3 || parts.Any(p => p.Length is < 1 or > 9 ||
            p.Any(c => c < '0' || c > '9') || (p.Length > 1 && p[0] == '0')))
            throw new InvalidDataException("Invalid release version.");
        return new Version(int.Parse(parts[0], CultureInfo.InvariantCulture),
            int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture));
    }

    public static void ValidateIdentity(UpdateTarget target)
    {
        _ = ParseVersion(target.Version);
        if (target.Product != Product || target.Channel != Channel || target.Platform != Platform ||
            target.Package != Package || target.Name != $"Bubble-{target.Version}-win-x64.zip" ||
            target.Length <= 0 || target.Length > MaxBytes || target.Sha256 is null ||
            target.Sha256.Length != 64 || target.Sha256.Any(c => !(c is >= '0' and <= '9' or >= 'a' and <= 'f')))
            throw new InvalidDataException("Update target identity or digest is invalid.");
    }

    public static void ValidateNew(UpdateTarget candidate, string installed, UpdateTarget? highWater)
    {
        ValidateIdentity(candidate);
        var version = ParseVersion(candidate.Version);
        if (version <= ParseVersion(installed))
            throw new InvalidDataException("Update is not newer than the installed version.");
        if (highWater is not null)
        {
            ValidateIdentity(highWater);
            var high = ParseVersion(highWater.Version);
            if (version < high || (version == high && candidate != highWater))
                throw new InvalidDataException("Update rollback or same-version identity change rejected.");
        }
    }

    public static bool HttpsFeed(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
        string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Fragment) &&
        string.IsNullOrEmpty(uri.Query) && uri.AbsolutePath.EndsWith('/');

    public static bool MatchesFile(string path, UpdateTarget target)
    {
        ValidateIdentity(target);
        using var stream = File.OpenRead(path);
        return stream.Length == target.Length &&
            Convert.ToHexString(SHA256.HashData(stream)).Equals(target.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    public static UpdateTarget ReadTarget(JsonElement data) =>
        data.Deserialize<UpdateTarget>() ?? throw new InvalidDataException("Missing target.");
}
