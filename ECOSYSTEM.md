# Blood application ecosystem roadmap

These independent applications target Blood 0.0.27 and share reviewed libraries instead of duplicating upstream features. Repository names are provisional except for existing published projects; this is not a trademark clearance.

## Implemented foundations

| Project | Responsibility | Remaining acceptance |
| --- | --- | --- |
| [Smear](https://github.com/SamiAhmed7777/smear) | Static-first CMS, revision-aware pages and HTML export using the upstream html package | Native CLI acceptance; durable database, authenticated editor, themes and web UI |
| [DripDrop](https://github.com/SamiAhmed7777/dripdrop) | Resumable bounded transfer verification | Authenticated transport, disk-backed resume, independent sender/receiver integration |
| [Heritage](https://github.com/SamiAhmed7777/heritage) | Immutable versions, deduplicated verified content, restore, validated versioned checkpoints | Native atomic checkpoint acceptance; crash/power-loss recovery, permissions and encryption |
| [Bloodline](https://github.com/SamiAhmed7777/bloodline) | Three-way synchronization plans, explicit conflict/deletion review | Durable state, real two-directory sync, atomic apply and rollback, private family sharing |

The first workspace check and lint passed, with 22 VM tests across these projects, including an offline interoperation test. Native executable acceptance was blocked by an unavailable Clang 16+ environment; no network service or production storage is represented as complete.

## Implemented second-wave application cores

All six projects below now contain native Blood application cores, 19 passing VM tests in total, and zero lint findings. Their first public main-branch commits and files were verified. Each project still needs the next acceptance gate below; these are not finished user-facing services.

1. **[Know Yourself](https://github.com/SamiAhmed7777/know-yourself)** — Registry and searchable knowledge catalog; reuse upstream JSON, HTTP and persistent database functionality. Demonstrate publishing & querying immutable artifact metadata, with integrity validation.
2. **[Pulse](https://github.com/SamiAhmed7777/pulse)** — Service monitoring application, not a replacement for the existing metrics library. Demonstrate health checks, incident transition, recovery and bounded history.
3. **[BloodFlow](https://github.com/SamiAhmed7777/bloodflow)** — Automation and task orchestration. Demonstrate dependency scheduling, cycle rejection, cancellation and retry limits with deterministic tests.
4. **[BloodStream](https://github.com/SamiAhmed7777/bloodstream)** — Media library and streaming application. Reuse existing HTTP and byte facilities; demonstrate range-safe streaming and metadata lookup against authorized local media.
5. **[Infuse Me](https://github.com/SamiAhmed7777/infuse-me)** — Commerce application integrating existing Blood Pay and wallet APIs rather than duplicating them. Implemented atomic multi-item inventory reservation, locked quotes, idempotent orders, unique invoice binding and current-snapshot Blood Pay assessment (8 application and 5 upstream VM tests passed). No actual wallets, funds or fulfillment.
6. **[BloodCell](https://github.com/SamiAhmed7777/bloodcell)** — Spreadsheet engine/application. Demonstrate typed cells, formula dependency resolution, cycle detection and safe import/export with actual fixtures.

## Next implementation cycle

- Persist state with upstream database and filesystem facilities; prove restart recovery.
- Add real consumer examples and native executable acceptance.
- Infuse Me now binds immutable invoices to the order's currency, amount, unique receiving address and confirmation threshold using Blood Pay. Next: durable address uniqueness, authenticated chain snapshots, persistence and fulfillment acceptance. Never accept a mock confirmation as real payment.
- Build real HTTP and UI integrations using upstream libraries, then conduct end-to-end tests. No live services are implied by the current deterministic tests.

## Completion gates

- Reviewed upstream dependencies; no duplicate foundational packages.
- Independently versioned public repository containing native Blood implementation, runnable examples and documented limitations.
- Compiler check, lint, VM tests, negative-path tests, and native executable acceptance when tooling is available.
- Reproducible dependency versions and independent real consumer integration when applicable.
- Never claim production readiness solely from mocked or in-memory tests.


## Third wave: published application cores

Seven separate public repositories, 21 passing VM tests and zero lint findings, source verified against published commits. All are early application-specific libraries; no production use or live service acceptance.

| Project | Implemented | Next |
| --- | --- | --- |
| [SpeakWithHonor](https://github.com/SamiAhmed7777/speakwithhonor) | Ordered conversation history, membership checks, cursor pagination, idempotent retry | Secure authenticated transport, persistence, reviewed encryption |
| [OnMySacredHonor](https://github.com/SamiAhmed7777/onmysacredhonor) | Experimental AES-GCM record envelope via upstream crypto; synthetic inputs only | Vetted cryptographic provider, KDF, key lifecycle, durable unique nonces, audit; never use real credentials yet |
| [Vessel](https://github.com/SamiAhmed7777/vessel) | Segment-prefix API route selection | Use existing HTTP/TLS package for proxy implementation |
| [Volume](https://github.com/SamiAhmed7777/volume) | Double-entry journal, balances, idempotency and reversal | Durable ledger, reporting, audit |
| [Slides](https://github.com/SamiAhmed7777/slides) | Revision-aware notes, search and Heritage notebook backup/recovery | Native restart, upstream markdown, Bloodline integration |
| [Paper Plane](https://github.com/SamiAhmed7777/paper-plane) | Mail draft and outbox state transitions | Standards-based mail transport and explicit send authorization |
| [Blood Bible](https://github.com/SamiAhmed7777/blood-bible) | Verified public-domain WEBP corpus import (66 books, 1189 chapters, 31098 nonblank verses), chapter navigation and terminal reader | Native CLI acceptance, bookmarks and cross-references |

## Additional application backlog

Do not create placeholder repositories; implement tested domain functionality first and review existing Blood packages before each commit. Names are provisional pending conflict checks: Transfusion (deployment orchestration), unnamed durable job queue (only if not already covered by BloodFlow; Hemoglobin is reserved for the app marketplace), Incision (API acceptance testing using existing HTTP and verify packages), Blueprint (application scaffolding and SDK integration rather than duplicating Blood's project creation or OpenAPI features), Lifeblood (CRM), Instinct (authorized read-only computer inventory/administration first), Gather (community forum), Keepsake (photo catalog backed by Heritage), and shared identity (authorization integration over established upstream auth primitives, not custom authentication crypto).

## Checkpoint milestone

[Heritage checkpoint implementation](https://github.com/SamiAhmed7777/heritage/commit/e1aa21b7cce166adf9b8557f1b2a135a61e73f9a) now exports and reopens full version history and deduplicated binary content. Checksums, blob sizes, paths and contiguous revisions are validated; invalid or unreferenced data is rejected. Six Heritage VM tests passed (four prior, two new), check and lint passed. A single-writer file adapter uses upstream atomic rename and bounded no-follow reads. Its MemFs test compiles but native acceptance remains blocked by missing Clang 16+; real restart and fsync/power-loss behavior remain unverified. Bloodline now consumes three reconstructed Heritage checkpoints, rejects malformed/incomplete inputs, and demonstrates recovered push and conflict planning (8 Bloodline VM tests, two new; check/lint passed). Next: run native test and verify real two-directory restart/recovery.

## Blood Bible corpus milestone

[Implementation](https://github.com/SamiAhmed7777/blood-bible/commit/86e75e50934dc4c45209062bdb755c956e20792b): pinned official public-domain WEBP VPL import, exact corpus SHA-256, 66 independently pinned book shards and offline terminal entry. 73 VM tests passed (7 library and 66 actual-book fixture tests), check and lint passed. Full single-file VM exceeded memory cap; all shard verifications passed. Publisher's five blank source entries are omitted, never reconstructed. Corpus is generated locally by the reproducible importer; native CLI/full-edition acceptance remains blocked by missing Clang 16+. Next: Hermes native run and accessibility/bookmark acceptance.

## Notebook backup milestone

[Slides commit](https://github.com/SamiAhmed7777/slides/commit/7bda0f3d4c46275a0e4aa37550e26c722eea89c1) validates ordered immutable notebook revisions, integrates the existing Heritage vault and demonstrates recovered historical revisions and stale-backup rejection. Six VM tests passed, check/lint passed; native disk/process recovery and UI remain unverified.

See [native acceptance queue](NATIVE-ACCEPTANCE.md) for the exact-source test matrix across both roadmaps.


## Application expansion — Sami's December 31 direction

Newly approved names: **Hemoglobin** (application marketplace), **Veins**
(self-hosted cloud application), **Microfilm** (package registry UI), and
**Heart** (shared desktop GUI framework/application shell), and **TrumpetGit**
(Git hosting and repository management, elephant symbol). Use functional
titles for all other new work; do not rename published projects without approval. The former
provisional Hemoglobin job queue name is retired. Keep the existing crypto
roadmap and recovery priorities.

| Function | Reuse / non-duplication | First concrete acceptance |
| --- | --- | --- |
| Hemoglobin — application marketplace | Know Yourself immutable registry; upstream package tooling | Curated platform-specific exact-release selection, signature review and verified no-install fixture |
| Veins — cloud application | BloodFlow, Pulse, Heritage, Bloodline; existing deployment backlog | Offline capacity admission and dependency plan; isolated local simulation, no provider billing |
| Bubble — web browser (working name) | Chromium engine via reviewed maintained embedding integration, Blood application shell and original UI; no duplicate engine | Accessible local navigation/history, sandboxed web content, standard Chromium extension compatibility; separately verify permitted Chrome Web Store installation before claiming it |
| Heart — desktop UI integration | Upstream ui, ui.app, tui; don't create a competing widget toolkit | Reusable application shell and keyboard/screen-reader-tested sample on Windows |
| Development environment | blood-dev-environment, upstream LSP/compiler/editor integration | Local project open, check/test diagnostics and accessibility |
| Microfilm — package registry UI | Know Yourself and official blood pkg; no competing package protocols | Search published immutable test artifacts and verify pinned release |
| Document editor | Smear/Slides and Heritage; upstream HTML/Markdown | Edit, save, reopen and export a local document without losing revisions |
| Spreadsheet | BloodCell | Durable typed workbook, dependency recalculation, save/reopen and CSV |
| System monitoring | Pulse | Bounded local observation and durable incident recovery |
| Remote desktop | Existing reviewed platform remote-desktop APIs only; no agent execution or covert access | User-consented local disposable session, accessible keyboard controls, disconnect/revoke |
| TrumpetGit — Git hosting and repository management | Upstream Git reader, existing Git/Gitea; existing agent-bridge unchanged | Read-only authorized local repository viewer and commit history, then reviewed Git hosting integration; elephant symbol; no new server or credential scope |
| Backup and recovery | Heritage + Bloodline + DripDrop | Independently verified restore of synthetic directory through a separate process |
| Media player | BloodStream | Authorized local media playback and accessible controls using vetted platform codecs |
| Calendar and contacts | Standard calendar/contact formats, existing Paper Plane/Volume app integration | Local import/export and search with synthetic fixtures |
| Accessibility suite | SamiOSK and SamiType; upstream UI | Non-invasive keyboard navigation and accessible local sample; no modification to existing private project access |

First source candidates under [applications/](applications/README.md):
Hemoglobin, Veins, Microfilm, and Heart (plus the separate Heart demo).
Twelve authored test blocks: 3+3+4+1+1, not run in this environment.
Microfilm reuses Know Yourself for exact package metadata and content checks;
Heart uses the official Blood v0.0.27 native UI toolkit, not a new rendering
system. Microfilm CLI and Heart native window are authored, not yet built.
Use pinned existing dependencies. Staged packages
are not production deliverables or separate public repository releases.
A real compiler/native/consumer acceptance report is required before promotion.
Check the exact existing implementation and PRs for every row before coding.
For all subsequent rows add real, bounded tested functionality in the existing
repository where applicable rather than create placeholders. Preserve the
no-charge rule: no paid CI/services, real funds, live deployment or new
consensus rules; never disrupt the Classic/TRI7 recovery priority. Hermes
handles native acceptance in the existing bounded queue, not duplicate jobs.

## Continuing implementation candidates

- [BloodCell PR #1](https://github.com/SamiAhmed7777/bloodcell/pull/1), head `c3474b1c86162f287d05b1608b3e81a6f684b826`: formula-preserving rectangular workbook snapshot, Heritage backup/reopen, strict numeric CSV with upstream csv, value-only export. Five authored tests (unrun); real process restart and native compiler acceptance pending.
- [Pulse PR #1](https://github.com/SamiAhmed7777/pulse/pull/1), head `d6a8d4e3185c9a8e13acff64d082fe5e800f8780`: validated monitor checkpoints and Heritage revisions preserve incident and recovery streaks. Four authored tests (unrun); an independent bounded Python reference model explored 20,654 transitions, not Blood test evidence. Native/compiler and real process restart pending. Veins keeps its previously reviewed Pulse revision until these gates pass.
- TrumpetGit is the user-approved name for the Git hosting application. Its symbol must be an elephant. The custom logo remains open. First source candidate [TrumpetGit](applications/trumpetgit/README.md) uses official pinned Git and HTML packages for bounded local first-parent history and static escaped HTML report with elephant glyph, plus a Blood-native repository/issue/pull/review policy core. Nine Blood tests authored, unrun. Independent Python fixture-only preparation passed (two synthetic commits, one empty repository; compiled TrumpetGit NOT run). No hosting/authentication or remote Git transport claimed. Do not rename existing Git/Gitea repositories or recreate upstream protocol machinery.


## TrumpetGit — full independent Git forge (Sami's clarified scope)

TrumpetGit targets a complete self-hosted, Git-compatible software forge,
not a local viewer alone, a Gitea skin, or a visually identical interface
of an existing proprietary service. Use existing Git plumbing and standard
transport protocols, with an original Blood application/control plane.

| Stage | Functional requirements / acceptance |
|---|---|
| Foundation | Real Git repository creation, browsing, clone/fetch/push, branches, tags, commit views, diffs, releases, hosting-compatible bare repositories; proven with standard Git clients on isolated fixtures |
| Identity and permissions | Established authentication/session/SSH-key primitives, repository visibility, teams/orgs, scoped roles, audit; independently exercised unauthorized access denial and revoke |
| Collaboration | Issues, comments, labels, milestones, assignments, discussions, pull requests, review threads, conflict reporting, branch protection, approved atomic merge, rules pinned to current refs |
| Automation and integrations | CI status integration, isolated user-authorized runner model, webhooks, API tokens with scope and revocation, release artifacts and Microfilm/Hemoglobin interoperability; no untrusted autonomous command execution |
| Operations | Durable data using upstream DB, Git-aware backups and restore, migration/import/export, bounded requests, accessibility, logs, reproducible self-hosted package, Linux/Windows acceptance |
| Release gates | Actual HTTP/SSH interoperability, permission tests across repositories, review/merge race handling, crash recovery, documented limitations, independent review, no-cost local acceptance before any deployment |

Initial implementation: bounded read-only report and private-by-default
repository membership, issue state, pull request base/head identity,
generation-bound review and stale/downgraded/self-approval rejection.
Nine authored tests: four report tests, five forge policy tests. All unrun
in the authoring environment. The fixture-only independent Git test passed;
no Blood compiler/server/authentication or data persistence has been proven.
The pure policy core trusts actor/ref observations from a future vetted
server adapter and is not by itself an auth system or merge authorization.
Do not create duplicate servers or mutate the user's existing Gitea.

## Bubble browser proposal

Working name proposed by Sami: **Bubble**. Build an original Blood-based browser application using a maintained Chromium-compatible browser engine rather than rewriting the rendering and JavaScript engines. Blood should own the application shell, navigation, tabs, bookmarks/history, settings and ecosystem integration. Use established Chromium security boundaries and extension architecture rather than custom privileged extension bridges. Chrome Web Store access and extension installation are explicit compatibility goals, not guaranteed; verify upstream embedding support, relevant store terms, supported extension APIs, install/update and permission consent on disposable local fixtures before claiming compatibility. No exact Chrome UI clone, no protected artwork, no paid engine or service, no unsafe sandbox bypass, no production deployment. Do not duplicate the existing preview or native migration branches.

- [Bubble Windows preview PR #2](https://github.com/SamiAhmed7777/bloodline/pull/2), head `4d69333fb5f1d0480cb2ff4a0c57ec30bbfe59ea`: C# / WebView2 working preview built on public Windows CI, 22 navigation assertions passed; Sami reported approximately 412 MB RAM versus Firefox 2.5 GB (uncontrolled and not a verified comparative benchmark). Keep this preview intact.
- [Bubble Blood-native migration PR #4](https://github.com/SamiAhmed7777/bloodline/pull/4), head `f2e6e15c2db1f9999a7153c7a8c01fd637fbf110`: genuine Blood 0.0.27 memory-target and extension-consent policy, compiler check and lint passed, five VM tests passed in CI. No native Windows WebView2 host, real extension installation, or measured RAM reduction yet. Next: reviewed Win32/COM integration, Heart/native UI, safe activity-aware memory application, local Manifest V3 extension fixtures, then separately verify store compatibility. Benchmark whole process groups under identical workloads. Keep browser security and runtime updates intact.
- [Bubble updater PR #5](https://github.com/SamiAhmed7777/bloodline/pull/5), head `73e072a299a176027c4a734fa645b371529182c2`: Windows build and 22 navigation + 23 update policy assertions passed after fixing the event-registration line break. Signed feed and installation remain intentionally disabled; independent Windows and signed-fixture acceptance still required. Free GitHub Actions artifact, no production signing root or release.
- [Bubble daily-browser PR #6](https://github.com/SamiAhmed7777/bloodline/pull/6), head `cad1f2002c62a87a648efdcd2264d54d28d6d96a`: ChatGPT shortcut, ordinary same-profile user-initiated popup handling, explicit bookmarks (no automatic history), scheme/host indicator, zoom and keyboard support. Windows CI passed (22 navigation assertions, 23 update assertions, daily-browser feature checks, Windows x64 package; artifact 18391841810 on run 53115474709); native interactive acceptance still pending. Sami wants Bubble as his everyday ChatGPT and project-management browser, ultimately with a Blood/Heart application shell. Priority next: native popup/login compatibility on disposable identities and profiles, accessibility with SamiOSK, safe download/attachment flow, permission prompts and per-site settings, measured comparable memory, signed updater installation and extension compatibility; keep existing C#/Chromium preview until verified native host parity. Do not use real account credentials, spoof browser identity, bypass OAuth/provider checks, or replace a functioning version before acceptance.
- [Elevator Windows preview PR #3](https://github.com/SamiAhmed7777/bloodline/pull/3), head `c7988e6ca38a02fb274cef8a211a62079625604e`: Windows RDP client preview with local RustDesk metadata import, 38 synthetic assertions and Windows package build passed. Hermes requested native disposable desktop acceptance; no live session or RustDesk protocol support claimed. Do not create a second client or import credentials.
