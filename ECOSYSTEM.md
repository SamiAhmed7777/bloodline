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
