using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Bubble;

internal sealed record UpdateResult(bool Staged, string Message);

internal sealed class UpdateService : IDisposable
{
    // Provision only after a separate Bubble signing-root ceremony. Neither
    // an unsigned GitHub release nor an untrusted on-disk root enables updates.
    private const string MetadataUrl = "", TargetsUrl = "";
    private static string Installed => typeof(UpdateService).Assembly.GetName().Version!.ToString(3);
    private static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BubblePreview", "Updates");
    private static string Helper => Path.Combine(AppContext.BaseDirectory, "Bubble.UpdateVerifier.exe");
    private readonly CancellationTokenSource stopping = new();
    public bool Configured => UpdatePolicy.HttpsFeed(MetadataUrl) && UpdatePolicy.HttpsFeed(TargetsUrl) &&
        typeof(UpdateService).Assembly.GetManifestResourceInfo("Bubble.UpdateRoot.json") is not null &&
        File.Exists(Helper);

    public async Task<UpdateResult> CheckAndStageAsync()
    {
        if (!Configured)
            return new(false, $"Bubble {Installed} preview. Automatic updates will be enabled after a separately signed Bubble release feed is configured. No updates have been downloaded.");
        try { return await Task.Run(() => CheckCore(stopping.Token), stopping.Token); }
        catch (OperationCanceledException) { return new(false, "Update check cancelled."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            InvalidDataException or JsonException or KeyNotFoundException or InvalidOperationException or
            ArgumentException or System.ComponentModel.Win32Exception or TimeoutException)
        {
            return new(false, "Update check could not be verified. No update was installed.");
        }
    }

    private static async Task<UpdateResult> CheckCore(CancellationToken token)
    {
        Directory.CreateDirectory(DirectoryPath);
        using var mutex = new FileStream(Path.Combine(DirectoryPath, "check.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var root = Path.Combine(DirectoryPath, "embedded-root.json");
        using (var embedded = typeof(UpdateService).Assembly.GetManifestResourceStream("Bubble.UpdateRoot.json")
            ?? throw new InvalidDataException("No embedded trust root."))
        using (var buffer = new MemoryStream())
        {
            embedded.CopyTo(buffer);
            Save(root, buffer.ToArray());
        }
        var state = Path.Combine(DirectoryPath, "high-water.json");
        UpdateTarget? high = null;
        if (File.Exists(state))
        {
            if (new FileInfo(state).Length > 8192) throw new InvalidDataException("Invalid update state.");
            high = JsonSerializer.Deserialize<UpdateTarget>(File.ReadAllBytes(state))
                ?? throw new InvalidDataException("Invalid update state.");
            UpdatePolicy.ValidateIdentity(high);
        }
        var datastore = Path.Combine(DirectoryPath, "metadata");
        Directory.CreateDirectory(datastore);
        var common = new[] { "--trust-root", root, "--metadata-url", MetadataUrl, "--targets-url", TargetsUrl,
            "--datastore", datastore, "--product", UpdatePolicy.Product, "--channel", UpdatePolicy.Channel,
            "--platform", UpdatePolicy.Platform, "--package", UpdatePolicy.Package };
        var info = await Invoke("check", [..common, "--installed", Installed,
            "--high-water", high?.Version ?? Installed], token);
        if (!info.GetProperty("available").GetBoolean())
            return new(false, $"Bubble {Installed} — no newer authenticated release is available.");
        var release = UpdatePolicy.ReadTarget(info.GetProperty("target"));
        UpdatePolicy.ValidateNew(release, Installed, high);
        // Commit the authenticated version and immutable identity before downloading.
        Save(state, JsonSerializer.SerializeToUtf8Bytes(release));
        var stage = Path.Combine(DirectoryPath, "staged", release.Version);
        Directory.CreateDirectory(stage);
        var path = Path.Combine(stage, release.Name);
        string[] identity = [..common, "--target-name", release.Name, "--version", release.Version,
            "--length", release.Length.ToString(CultureInfo.InvariantCulture), "--sha256", release.Sha256];
        if (!File.Exists(path) || !UpdatePolicy.MatchesFile(path, release))
            _ = await Invoke("download", [..identity, "--staging", stage], token);
        var verified = await Invoke("verify-target", identity, token);
        if (!verified.GetProperty("authenticated").GetBoolean() || !UpdatePolicy.MatchesFile(path, release))
            throw new InvalidDataException("Staged package is not authenticated.");
        return new(true, $"Bubble {release.Version} is verified and staged at:\n{path}\n\nThe preview does not extract, execute, or replace the running browser. Restart installation requires a separately reviewed installer.");
    }

    private static void Save(string path, byte[] bytes)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.WriteThrough))
            { f.Write(bytes); f.Flush(true); }
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static async Task<JsonElement> Invoke(string command, string[] args, CancellationToken token)
    {
        var start = new ProcessStartInfo(Helper) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = AppContext.BaseDirectory };
        start.ArgumentList.Add(command);
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Verifier could not start.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(10));
        try
        {
            var stdout = ReadBounded(child.StandardOutput, 16384, deadline.Token);
            // Progress messages are drained without accumulating them.
            var stderr = Drain(child.StandardError, deadline.Token);
            await Task.WhenAll(stdout, stderr, child.WaitForExitAsync(deadline.Token));
            using var result = JsonDocument.Parse(await stdout);
            if (child.ExitCode != 0 || !result.RootElement.GetProperty("ok").GetBoolean())
                throw new InvalidDataException("Update verifier rejected the operation.");
            return result.RootElement.Clone();
        }
        finally
        {
            if (!child.HasExited) { child.Kill(entireProcessTree: true); await child.WaitForExitAsync(); }
        }
    }

    private static async Task<string> ReadBounded(StreamReader reader, int limit, CancellationToken token)
    {
        var buffer = new char[1024];
        var output = new System.Text.StringBuilder();
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), token)) != 0)
        {
            if (output.Length + count > limit) throw new InvalidDataException("Verifier output exceeded its limit.");
            output.Append(buffer, 0, count);
        }
        return output.ToString();
    }

    private static async Task Drain(StreamReader reader, CancellationToken token)
    {
        var buffer = new char[2048];
        while (await reader.ReadAsync(buffer.AsMemory(), token) != 0) { }
    }

    public void Dispose() { stopping.Cancel(); }
}
