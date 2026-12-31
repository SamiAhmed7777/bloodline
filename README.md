# Bloodline
A native Blood family-file synchronization foundation. Heritage owns file
versions; DripDrop assembles verified file bytes; Bloodline models a three-way
sync plan against a common ancestor.

The planner compares exact content hashes/sizes, ignores device-local revision
numbers, emits push or pull for one-sided changes, and refuses to silently
resolve conflicts. Deletions require review rather than execution; incomplete
snapshots and malformed/duplicate paths are rejected. The host must authenticate
snapshots, establish completeness and bind them to a common sync root.
No network transport, automatic file writes, deletion, account system,
or production family-sharing service is implemented.

Blood 0.0.27: resolve pinned dependencies with blood pkg lock; blood check;
blood lint; blood test --engine vm. The combined consumer test resumes a
DripDrop transfer, imports a Heritage version, plans synchronization and
copies verified bytes while retaining previous versions. Next: native test,
persisted sync baseline, conflict UI, safe path adapter and authenticated
peer transport.

`plan_checkpoints` consumes three validated Heritage checkpoints and computes
an offline plan after reconstruction. It rejects corrupt or incomplete
snapshots; authentication, common-root identity and completeness remain
caller responsibilities. No actual filesystem restart or sync application
is claimed. Heritage dependency is pinned to the checkpoint implementation.
