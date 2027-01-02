# Bubble native migration — policy foundation

This is genuine Blood 0.0.27 application policy, not an executable browser and not wired into the existing C# Windows preview. Keep that working preview and its separate browser data intact.

## Architecture and gates

- Move the native shell, tab and history state, accessibility and settings into Blood, using Heart and upstream UI where Windows embedding can be demonstrated. Upstream Windows UI remains experimental. Reuse the supported Chromium rendering engine (native WebView2 on Windows initially); engine source code is not Blood. Any necessary reviewed ABI glue must remain isolated and explicitly disclosed.
- Prove a native Win32 WebView2 environment/controller with an isolated test profile and secure default navigation first, including callback lifetime, threading, teardown, focus, accessibility and no .NET UI host. Blood's FFI supports C/ABI calls; actual COM host and embedded native window integration are not implemented here.
- Reuse one environment across tabs. Lazy-create inactive tabs; lower memory target only after observed quiet time. Suspending requires opt-in and confirmed no activity; protect audio, downloads, capture, unsaved input, pinned tabs and extension activity. Default unknown observations to normal, never destructively discard tabs. Reject stale async commands on activation or activity changes. Implement actual host generation tracking and resumption before claiming memory savings.
- Start extension support with installed runtime capability detection, explicit user-selected local unpacked Manifest V3 test extensions, reviewed permissions, exact content confirmation, and enable/disable/remove controls. Do not copy browser profiles or extensions from another browser automatically. No store bypass, unsafe switches, sandbox disabling or TLS weakening. WebView2 supports unpacked extensions but lacks standard popup/toolbar entry points. Chrome Web Store install and full extension compatibility are separate milestones, not guaranteed. Investigate a maintained Chromium integration with supported extension UI if WebView2 limits remain. Keep the same application interface and benchmark each adapter.
- No default-browser registration, production release or paid services. The upstream Blood toolchain is pre-alpha; use maintained engine security updates, keep runtime isolation and do not rely on unaudited TLS.

## Reproducible memory acceptance

Sami observed Bubble 0.1.0 at approximately 412 MB and Firefox at 2.5 GB; tab counts and associated processes were not controlled. Treat as a useful observation, not a verified comparative benchmark.

Use the same computer, engine versions/OS, screen scaling, local fixtures and URLs; restart browsers with clean separate profiles. Measure startup/idle at 60s, 1/5/10 identical tabs, after 10 minutes idle, reactivation, and 1/3 benign test extensions. Include all associated Chromium/Firefox processes; record per-process and aggregate private working-set/commit (do not sum shared working set indiscriminately), responsiveness, CPU, and tab-state preservation. Repeat at least three times and report median and range. Compare native Bubble to exact preview baseline as well as Firefox with equivalent settings. Aim for <= baseline for the same workload; do not promise a fixed memory figure, especially with extensions.

## Status

Pure policy test candidate only. No COM binding, rendered page, extension loading or RAM improvement has been demonstrated by the Blood code. CI runs check/lint and VM policy tests; native Windows host and real extension/memory acceptance are independent gates. Test without private data or real credentials.
