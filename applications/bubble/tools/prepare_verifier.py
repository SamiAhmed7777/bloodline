"""Prepare a Bubble-scoped build of the existing Classic TUF verifier.
No network access, signing, or modifications to the source repository here.
"""
import hashlib
from pathlib import Path
import sys
import subprocess

PINNED = {
    "Cargo.toml": "2fa1c1fb91bb171a667475bea7d0d0f30d6ed9e2",
    "Cargo.lock": "e216333d70efe639969b2a38fc129f07ee8a1957",
    "src/main.rs": "4165130766fce788cc845060db88469e5e34f663",
}

def blob_hash(data):
    return hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest()

def checked_source(root, path):
    data = subprocess.check_output(["git", "-C", str(root), "cat-file", "blob",
                                    f"HEAD:contrib/tri-update-verifier/{path}"])
    if blob_hash(data) != PINNED[path]:
        raise SystemExit(f"Unexpected pinned source blob: {path}")
    return data

def one(s, old, new):
    if s.count(old) != 1:
        raise SystemExit(f"Verifier adapter source drift: {old[:80]}")
    return s.replace(old, new, 1)

def section(s, start, end, replacement):
    a, b = s.index(start), s.index(end, s.index(start))
    return one(s, s[a:b], replacement)

def prepare(source, destination):
    files = {path: checked_source(source, path) for path in PINNED}
    s = files["src/main.rs"].decode("utf-8")
    s = one(s, 'const CHANNEL: &str = "stable";', 'const CHANNEL: &str = "preview";')
    s = section(s, "fn expected_package_name(", "fn require_package_name(", '''fn expected_package_name(platform: &str, package: &str, version: &str) -> Option<String> {
    version_tuple(3, version).ok()?;
    match (platform, package) {
        ("windows-x64", "portable-zip") => Some(format!("Bubble-{version}-win-x64.zip")),
        _ => None,
    }
}

fn require_scope(product: &str, channel: &str, platform: &str, package: &str) {
    if product != "bubble" || channel != CHANNEL ||
        expected_package_name(platform, package, "0.0.0").is_none() {
        fail("unsupported Bubble product, channel, platform or package");
    }
}

''')
    s = section(s, "fn components_for(", "#[derive(Debug)]", "fn components_for(_product: &str) -> usize { 3 }\n\n")
    s = one(s, 'unwrap_or_else(|| "triangles_v5".into())', 'unwrap_or_else(|| "bubble".into())')
    s = section(s, "const MAX_INVENTORY_BYTES:", "fn main() {", "")
    s = one(s, "check|download|verify-target|managed-inventory", "check|download|verify-target")
    s = one(s, '        "managed-inventory" => cmd_managed_inventory(&flags),\n', "")
    s = s[:s.index("#[cfg(test)]\nmod managed_inventory_tests")]
    if '"triangles_v5"' in s or "cmd_managed_inventory" in s:
        raise SystemExit("Unexpected Classic-specific behavior in generated verifier")
    for path, data in files.items():
        target = destination / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(s.encode("utf-8") if path == "src/main.rs" else data)
    print("Pinned Classic verifier hashes matched; Bubble-only scope prepared.")

if __name__ == "__main__":
    prepare(Path(sys.argv[1]), Path(sys.argv[2]))
