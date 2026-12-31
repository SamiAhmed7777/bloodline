# Blood application ecosystem roadmap

These independent applications target Blood 0.0.27 and share reviewed libraries instead of duplicating upstream features. Repository names are provisional except for existing published projects; this is not a trademark clearance.

## Implemented foundations

| Project | Responsibility | Remaining acceptance |
| --- | --- | --- |
| [Smear](https://github.com/SamiAhmed7777/smear) | Static-first CMS, revision-aware pages and HTML export using the upstream html package | Native CLI acceptance; durable database, authenticated editor, themes and web UI |
| [DripDrop](https://github.com/SamiAhmed7777/dripdrop) | Resumable bounded transfer verification | Authenticated transport, disk-backed resume, independent sender/receiver integration |
| [Heritage](https://github.com/SamiAhmed7777/heritage) | Immutable versions, deduplicated verified content, restore | Durable atomic storage, crash recovery, permissions and encryption |
| [Bloodline](https://github.com/SamiAhmed7777/bloodline) | Three-way synchronization plans, explicit conflict/deletion review | Durable state, real two-directory sync, atomic apply and rollback, private family sharing |

The first workspace check and lint passed, with 22 VM tests across these projects, including an offline interoperation test. Native executable acceptance was blocked by an unavailable Clang 16+ environment; no network service or production storage is represented as complete.

## Next separate repositories

Each project must verify existing upstream Blood packages and current ecosystem implementations before its first code commit. Do not create a README-only repository.

1. **Know Yourself** — Registry and searchable knowledge catalog; reuse upstream JSON, HTTP and persistent database functionality. Demonstrate publishing & querying immutable artifact metadata, with integrity validation.
2. **Pulse** — Service monitoring application, not a replacement for the existing metrics library. Demonstrate health checks, incident transition, recovery and bounded history.
3. **BloodFlow** — Automation and task orchestration. Demonstrate dependency scheduling, cycle rejection, cancellation and retry limits with deterministic tests.
4. **BloodStream** — Media library and streaming application. Reuse existing HTTP and byte facilities; demonstrate range-safe streaming and metadata lookup against authorized local media.
5. **BloodCart** — Commerce application integrating existing Blood Pay and wallet APIs rather than duplicating them. Demonstrate inventory, a deterministic checkout and idempotent order state transitions with no real funds.
6. **BloodCell** — Spreadsheet engine/application. Demonstrate typed cells, formula dependency resolution, cycle detection and safe import/export with actual fixtures.

## Completion gates

- Reviewed upstream dependencies; no duplicate foundational packages.
- Independently versioned public repository containing native Blood implementation, runnable examples and documented limitations.
- Compiler check, lint, VM tests, negative-path tests, and native executable acceptance when tooling is available.
- Reproducible dependency versions and independent real consumer integration when applicable.
- Never claim production readiness solely from mocked or in-memory tests.
