# 🐘 TrumpetGit

Original Git repository-management application for the Blood ecosystem.
The goal is a full independent, self-hosted Git forge competing on
functionality with GitHub, Gitea and other Git services. This initial source
candidate combines a read-only local history report with the first bounded
Blood-native collaboration and access policy model; it is NOT yet a hosting server. The elephant glyph is the initial visual mark; custom logo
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
The compiler is unavailable in the authoring workspace. Nine Blood test
blocks are authored, not run (four report, five forge policy). The Python harness constructs synthetic local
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

## Forge control-plane milestone

The local pure model supports private-by-default repository records, owner-set roles, repository-scoped issue state, pull request base/head identities, generation-bound review, change-request blocking, and stale/self/downgraded approval handling. It does not prove actor identity, create actual Git repositories, persist records, access remote services or merge. The future authenticated service and trusted Git adapter must supply actor identity and verified refs; never expose the core directly to client-provided actor IDs or OIDs. Policy tests must be independently executed before integration.

## Full server development

1. Native validation of history and policy, then server-side persistent repository catalog and authenticated identity, permissions and audit.
2. Standard Git clone/fetch/push using established compatible Git transport mechanisms with explicit repository access; branches, tags, tree browsing, diffs, releases and protected refs.
3. Issue/comment/label/milestone, PR review threads, CI checks, atomic expected-ref merge, conflict handling and organization workflows.
4. API, scoped tokens, webhooks, release artifacts, package/marketplace integration. CI runner functionality must be isolated, explicitly authorized and reviewed.
5. Reproducible self-hosted packaging, migrations, backup and restore, accessibility, platform and interoperability acceptance. No visual clone of GitHub, no rewriting Git primitives unnecessarily, no changes to existing Gitea, no deployment without approval.

No fees and no production deployment.
