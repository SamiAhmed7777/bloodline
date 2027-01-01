# 🐘 TrumpetGit

Original Git repository-management application for the Blood ecosystem.
This initial source candidate is a read-only local history report, NOT a Git
hosting server. The elephant glyph is the initial visual mark; custom logo
design remains open.

Uses the official Blood v0.0.27 [git](https://github.com/anomalyco/blood/blob/v0.0.27/pkg/git/README.md)
and [html](https://github.com/anomalyco/blood/blob/v0.0.27/pkg/html/README.md)
packages. No new object parser, renderer, Git protocol, or Git command runner.

## Native acceptance (not yet performed)

In this package use official Blood 0.0.27 (b574eb11) and Clang 16+:
```
blood pkg lock
blood check
blood lint
blood test --engine vm
blood test --engine native
blood build trumpetgit.main -o trumpetgit
python3 tests/local_acceptance.py ./trumpetgit
```
The compiler is unavailable in the authoring workspace. Four Blood test
blocks are authored, not run. The Python harness constructs synthetic local
Git fixtures, compares report order and OIDs to independent Git commands,
checks escaped markup, empty repo behavior and no repository file mutation.
It does not download or connect to anything. Its fixture-only mode can be
run without a Blood compiler: `python3 tests/local_acceptance.py --fixture-only`.
Do not claim a native test pass until the compiled binary is exercised.

Run the eventual executable from the root of a trusted local repository and
redirect its stdout to an output path OUTSIDE that repository if desired.
Limit is 20 first-parent commits, with a library API capped at 100.
No account system, issues, remote push/pull, repository provisioning, hosting,
GitHub clone, authentication, production deployment or access expansion.
Upstream git supports worktrees and alternates; this preview is NOT safe to
expose as a multi-tenant service or use with untrusted repositories. No
secret or private repository content should be used in test fixtures.

Next: actual Linux/Windows CLI acceptance; independent clone/empty/packed
fixture review, accessible rendering, trusted local repository catalog;
then separately reviewed Git hosting via established Git/Gitea integration,
access controls and authorization, issue/PR workflows, backup and recovery.
No fees and no production deployment.
