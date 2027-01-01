"""Isolated native consumer acceptance. Only disposable, synthetic local Git."""
import argparse
import hashlib
import html.parser
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

class ReportParser(html.parser.HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.in_code = False
        self.oids = []
        self.text = []
        self.active = []
    def handle_starttag(self, tag, attrs):
        if tag == "code":
            self.in_code = True
        if tag in {"script", "iframe", "object", "embed"} or any(k.startswith("on") for k, _ in attrs):
            self.active.append(tag)
    def handle_endtag(self, tag):
        if tag == "code":
            self.in_code = False
    def handle_data(self, data):
        self.text.append(data)
        if self.in_code:
            self.oids.append(data)

def invoke(args, cwd, env):
    return subprocess.run(args, cwd=cwd, env=env, check=True, capture_output=True, timeout=20).stdout

def snapshot(root):
    return {
        p.relative_to(root).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
        for p in root.rglob("*") if p.is_file() and not p.is_symlink()
    }

def create_fixtures(root):
    home = root / "home"
    home.mkdir()
    env = {**os.environ, "HOME": str(home), "GIT_CONFIG_NOSYSTEM": "1",
           "GIT_CONFIG_GLOBAL": os.devnull, "GIT_TERMINAL_PROMPT": "0",
           "GIT_AUTHOR_NAME": "Fixture", "GIT_AUTHOR_EMAIL": "fixture@example.invalid",
           "GIT_COMMITTER_NAME": "Fixture", "GIT_COMMITTER_EMAIL": "fixture@example.invalid"}
    for key in list(env):
        if key.startswith("GIT_") and key not in {"GIT_CONFIG_NOSYSTEM", "GIT_CONFIG_GLOBAL", "GIT_TERMINAL_PROMPT", "GIT_AUTHOR_NAME", "GIT_AUTHOR_EMAIL", "GIT_COMMITTER_NAME", "GIT_COMMITTER_EMAIL"}:
            env.pop(key)
    empty, work = root / "empty", root / "work"
    empty.mkdir(); work.mkdir()
    for path in (empty, work):
        invoke(["git", "init", "-q", "-b", "main"], path, env)
        (path / ".git" / "hooks").mkdir(exist_ok=True)
        # Disable any template-provided hooks or external configuration.
        invoke(["git", "config", "--local", "core.hooksPath", str(root / "no-hooks")], path, env)
    for i, message in enumerate(("Initial fixture", "<script>alert(1)</script> & fixture")):
        (work / "fixture.txt").write_text(f"synthetic {i}\n", encoding="utf-8")
        invoke(["git", "add", "fixture.txt"], work, env)
        invoke(["git", "commit", "-qm", message], work, env)
    expected = invoke(["git", "log", "--first-parent", "-n", "20", "--format=%H"], work, env).decode().splitlines()
    assert len(expected) == 2 and len(set(expected)) == 2
    return empty, work, expected, env

def check(binary, repo, expected, env):
    before = snapshot(repo)
    data = invoke([str(binary)], repo, env).decode("utf-8")
    assert snapshot(repo) == before, "report modified repository files"
    parser = ReportParser(); parser.feed(data); parser.close()
    assert "TrumpetGit" in data
    assert not parser.active
    assert parser.oids == expected, (parser.oids, expected)
    if expected:
        assert "<script>alert(1)</script> & fixture" in parser.text
        assert "<script>" not in data
    else:
        assert "No commits yet." in parser.text

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("binary", nargs="?")
    ap.add_argument("--fixture-only", action="store_true")
    args = ap.parse_args()
    if not shutil.which("git"):
        ap.error("git executable unavailable")
    binary = None
    if not args.fixture_only:
        if not args.binary:
            ap.error("provide the compiled TrumpetGit binary or --fixture-only")
        binary = Path(args.binary).resolve(strict=True)
        if not binary.is_file():
            ap.error("binary must be a file")
    with tempfile.TemporaryDirectory(prefix="trumpetgit-fixture-") as t:
        empty, work, expected, env = create_fixtures(Path(t))
        print("Independent Git fixture: 2 commits, one empty repository; PASS")
        if args.fixture_only:
            print("TrumpetGit executable NOT tested")
            return
        check(binary, work, expected, env)
        check(binary, empty, [], env)
        print("Native history/escape/empty/no-write acceptance: PASS")
if __name__ == "__main__":
    main()
