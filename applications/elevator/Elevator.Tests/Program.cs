using Elevator;
using System.Text;
using System.Text.Json;

int count = 0;
void Check(bool value, string name) { if (!value) throw new Exception("Failed: " + name); count++; }
var temp = Path.Combine(Path.GetTempPath(), "elevator-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(temp, "peers"));
try
{
    var peer = Path.Combine(temp, "peers", "123456789.toml");
    var original = """
password = [1, 2, 3]
trusted_device_v2 = "synthetic-private-token"
[info]
hostname = "test-pc"
username = "synthetic-user"
platform = "Windows"
[options]
alias = "Office test"
rdp_password = "synthetic-secret"
""";
    File.WriteAllText(peer, original);
    File.WriteAllText(Path.Combine(temp, "RustDesk_local.toml"), "fav = ['123456789', '987654321']\n");
    File.WriteAllText(Path.Combine(temp, "peers", "bad.toml"), "broken =[");
    string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes("192.0.2.20:21118"));
    File.WriteAllText(Path.Combine(temp, "peers", "base64_" + encoded + ".toml"), "[info]\nhostname='direct-test'\n");
    var imported = RustDeskImport.Read(temp);
    Check(imported.Found, "config found");
    Check(imported.Profiles.Count == 3, "peer, favorite-only, encoded direct ID");
    Check(imported.Skipped == 1, "bad TOML skipped");
    var p = imported.Profiles.Single(x => x.RustDeskId == "123456789");
    Check(p.Name == "Office test" && p.SuggestedHost == "test-pc" && p.Favorite, "alias hostname favorite");
    Check(imported.Profiles.Any(x => x.RustDeskId == "987654321" && x.Favorite), "favorite-only peer");
    Check(imported.Profiles.Any(x => x.RustDeskId == "192.0.2.20:21118"), "encoded peer id");
    Check(imported.Profiles.All(x => x.Address == "" && x.UserName == ""), "no inferred target or imported username");
    string safe = JsonSerializer.Serialize(imported.Profiles);
    Check(!safe.Contains("synthetic-") && !safe.Contains("rdp_password"), "no secrets copied");
    Check(File.ReadAllText(peer) == original, "source unchanged");
    List<Profile> saved = [];
    Check(RustDeskImport.Merge(saved, imported.Profiles) == 3, "first import");
    var index = saved.FindIndex(x => x.RustDeskId == p.RustDeskId);
    saved[index] = saved[index] with { Name = "My label", Address = "rdp.example.test:3390", Clipboard = true };
    Check(RustDeskImport.Merge(saved, imported.Profiles) == 0, "no duplicate import");
    Check(saved[index].Address == "rdp.example.test:3390" && saved[index].Name == "My label" && saved[index].Clipboard, "preserve mapping");
    var store = Path.Combine(temp, "locations.json");
    ProfileStore.Save(store, saved);
    Check(ProfileStore.Load(store).SequenceEqual(saved), "save and reload");
    foreach (var good in new[] { "example.test", "host1", "192.0.2.10", "192.0.2.10:3390", "[2001:db8::1]", "[2001:db8::1]:3390" })
        Check(Rdp.ValidAddress(good), good);
    foreach (var bad in new[] { "123456789", "https://host", "host:0", "host:99999", "host:", "host\r\nredirectclipboard:i:1", "host /admin", "host\\x", "[broken]", "127.0.0.999", "a..b", "bad;host", "" })
        Check(!Rdp.ValidAddress(bad), "reject invalid input");
    string rdp = Rdp.Build(saved[index] with { Gateway = "gw.example.test", MultiMonitor = true });
    Check(rdp.Contains("full address:s:rdp.example.test:3390\r\n"), "address written");
    Check(rdp.Contains("authentication level:i:1") && rdp.Contains("enablecredsspsupport:i:1"), "strict auth and CredSSP");
    Check(rdp.Contains("prompt for credentials:i:1") && !rdp.Contains("password"), "native credential prompt");
    Check(rdp.Contains("redirectclipboard:i:1") && rdp.Contains("drivestoredirect:s:\r\n"), "opt-in sharing");
    Check(rdp.Contains("use multimon:i:1") && rdp.Contains("gatewayhostname:s:gw.example.test"), "display and gateway");
    try { Rdp.Build(saved[index] with { UserName = "test\r\nredirectclipboard:i:1" }); throw new Exception("accepted newline"); } catch (ArgumentException) { count++; }
    Console.WriteLine($"{count} Elevator assertions passed.");
}
finally { Directory.Delete(temp, true); }
