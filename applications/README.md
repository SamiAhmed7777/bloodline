# New application integration previews

Distinct packages staged in the existing ecosystem roadmap repository pending
native validation and separate repository publication. No duplication of the
registry, scheduler or monitor. No runtime infrastructure or paid APIs.

- **Hemoglobin** is the marketplace: reviewed release/platform selection
  and exact artifact-byte verification against Know Yourself. It does not
  install anything, sign a catalog, authenticate a publisher or download files.
- **Veins** is the cloud application: offline single-host capacity admission
  and dependency planning through BloodFlow and Pulse. It does not provision,
  deploy, monitor remotely, execute commands or manage production services.

Each package has three authored integration tests, not run yet. In each
package directory, use pinned official Blood 0.0.27 b574eb11 and Clang 16+:

    blood pkg lock
    blood check
    blood lint
    blood test --engine vm
    blood test --engine native

Hermes: record exact source SHA, lockfile/dependency identities, command
exit codes and counts, and distinguish actual compiled native execution from
compiler checks. No charges, real secrets, publishing artifacts or starting
production services. The compiler is unavailable in the authoring workspace.
After native acceptance, use approved no-charge isolated consumer tests,
then separate application repos; the connector currently has no repository
creation operation. Do not migrate existing repos or rename other projects.
