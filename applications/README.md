# New application integration previews

Distinct packages staged in the existing ecosystem roadmap repository pending
native validation and separate repository publication. No duplication of the
registry, scheduler, monitor, package manager or UI toolkit. No runtime infrastructure or paid APIs.

- **Hemoglobin** is the marketplace: reviewed release/platform selection
  and exact artifact-byte verification against Know Yourself. It does not
  install anything, sign a catalog, authenticate a publisher or download files.
- **Veins** is the cloud application: offline single-host capacity admission
  and dependency planning through BloodFlow and Pulse. It does not provision,
  deploy, monitor remotely, execute commands or manage production services.

- **Microfilm** is package discovery: read-only search snapshots, bounded
  pages, and explicitly selected artifact metadata/byte integrity through
  Know Yourself. Four authored library tests and a runnable synthetic CLI
  consumer. No competing registry protocol, package installation, signing
  or connection to a real package catalog.
- **Heart** is a shared application shell: reusable typed navigation,
  accessible labels with an explicit current state, large buttons and
  headings, composed with the official Blood `ui` and `ui.kit` packages.
  One authored shell label test and a separate Heart demo package with
  one headless scene interaction test. Demo uses native windows via upstream
  host, with keyboard activation, Escape to Home and text size preference.
  No custom render engine, global input capture or desktop automation.

- **TrumpetGit** targets a complete independent Git forge. The initial [source](trumpetgit/README.md) uses upstream Git/HTML for a bounded history report and adds a Blood-native repository membership, issue, pull request and review policy core. Nine Blood tests authored, unrun; independent Git fixture-only preparation passed, not the native binary test. No hosting, persistence or transport yet.

There are twenty-one authored test blocks in total across Hemoglobin (3),
Veins (3), Microfilm (4), Heart (1), Heart demo (1), and TrumpetGit (9);
none have been run in the authoring workspace. In each
package directory, use pinned official Blood 0.0.27 b574eb11 and Clang 16+:

    blood pkg lock
    blood check
    blood lint
    blood test --engine vm
    blood test --engine native

For the Microfilm CLI: `blood build microfilm.main -o microfilm-demo`
and run that executable. Inspect the two explicit synthetic releases and
the exact-pin integrity result; no installation should occur.

For Heart, build the `heart-demo` package with
`blood build heart_demo.main -o heart-demo`; use an isolated, renderer-capable
desktop to launch, navigate, toggle larger text, use keyboard Tab/Shift+Tab
and Escape, close normally, and verify accessible names/current-state text
with the platform screen reader. Record scene tests separately from live
GUI/assistive-technology tests. Blood v0.0.27 [ui README](https://github.com/anomalyco/blood/blob/v0.0.27/pkg/ui/README.md)
documents Linux Clang 19+ and Vulkan/wgpu/desktop development dependencies for
the GUI, and [Windows support](https://github.com/anomalyco/blood/blob/v0.0.27/docs/windows-bootstrap.md)
as experimental. Do not install paid software or claim cross-platform acceptance
unless actually exercised; headless-only jobs must report GUI as blocked.

Hermes: record exact source SHA, lockfile/dependency identities, command
exit codes and counts, and distinguish actual compiled native execution from
compiler checks. No charges, real secrets, publishing artifacts or starting
production services. The compiler is unavailable in the authoring workspace.
After native acceptance, use approved no-charge isolated consumer tests,
then separate application repos; the connector currently has no repository
creation operation. Do not migrate existing repos or rename other projects.
