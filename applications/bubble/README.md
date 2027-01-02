# Bubble — Windows preview 0.1.3

An original Windows browser shell using WinForms and the Microsoft Edge WebView2 Chromium runtime. This is a real web rendering host, **not yet a Blood-native executable**. The next milestone is an audited Heart/Blood native host integration; Chrome Web Store compatibility is not implemented or promised.

## Run a built preview (Windows 10/11 x64)

1. Extract the whole GitHub Actions artifact ZIP into a folder.
2. Open Bubble.exe. Keep the accompanying DLLs in the same folder.
3. If the engine is missing, the Microsoft Edge WebView2 Evergreen Runtime is required. Only get it from Microsoft: https://developer.microsoft.com/microsoft-edge/webview2/
4. Use only non-sensitive test sites in this unsigned developer preview. Do not bypass Windows security warnings.

No administrator access, default-browser registration, automatic installer or paid service is needed by Bubble. It uses a separate persistent profile at %LOCALAPPDATA%\BubblePreview\WebView2 and does not import your existing browser's profile. The app adds no telemetry, but the Microsoft runtime and visited sites have their own data behavior. DuckDuckGo receives search queries. Password autosave, autofill, downloads and site permission requests are disabled for this preview. No custom protocol handler or native bridge is exposed. The engine's standard certificate validation remains active.

## Build locally

With the free .NET 10 SDK and WebView2 Runtime installed, open a command prompt in this folder:
```bat
dotnet run --project Bubble.Tests
dotnet publish Bubble -c Release -r win-x64 --self-contained true -o publish
publish\Bubble.exe
```

## Test with Sami

- Launch, check that the new tab appears and address field receives focus.
- Enter example.com; confirm the actual web page and correct address.
- Open a second tab with Ctrl+T; then Ctrl+L and search for a harmless phrase.
- Switch tabs using Ctrl+Tab; verify independent page states.
- Try Back, Forward, Reload, Home; close a tab via Ctrl+W.
- With keyboard focus inside the page, repeat Ctrl+L and tab shortcuts. Verify focus using SamiOSK and a standard keyboard.
- Test browser layout at Windows 125%, 150%, and 200% scaling, plus high contrast.
- Try a denied file: URL; verify no local file is opened. Use test sites only.
- Report what happened, Windows version, and screenshot if useful. Avoid sharing private browsing information.

## Acceptance status

The CI suite exercises navigation/address policy and builds the Windows executable. Native interactive GUI and accessibility testing must be performed on a Windows desktop; a successful compile is not GUI acceptance.

## Signed update preview (0.1.1)

The existing Classic TUF verifier is built from pinned public source with a Bubble-only product/channel/package scope. The build adapter verifies the source Git blob identities and preserves the authenticated metadata and package download implementation. No signing secrets or borrowed Triangles trust roots are present.

- Automatic background checks at startup and every six hours when a signed feed is configured; manual Updates button.
- Updates are accepted only for product bubble, channel preview, platform windows-x64 and package portable-zip. The target name must be Bubble-X.Y.Z-win-x64.zip.
- Verified metadata high-water identity is saved before staging, and the exact download is checked again. Browser profile files and current binaries are not replaced.
- Stock preview intentionally has no embedded trust root or configured feed. It therefore performs no update network requests. Automatic extraction, executable launch, and installation are NOT implemented.
- Before enabling a feed: provision separate offline Bubble root keys, operational signing roles/thresholds/expiry, publish authenticated TUF metadata and versioned ZIP targets over HTTPS, then test key rotation, revocation, expiry, interrupted and corrupt downloads, rollback, and Windows restart/install recovery using disposable profiles. Do not use a CI fixture root for production.
- The verifier is spawned only while checking or staging; no permanent updater service. A non-Blood Windows host remains necessary in this preview.

## Daily browser preview (0.1.2)

- "Browse → Open ChatGPT" and a direct new-tab shortcut load https://chatgpt.com/ without spoofing any browser identity.
- User-initiated HTTP(S)/blank popups use the same WebView2 environment and profile, preserving ordinary opener relationships. Unsolicited popups and unsupported schemes are blocked. Closing a popup closes that specific tab.
- F6/Ctrl+L navigation, Ctrl+D explicit bookmarks, Ctrl+plus/minus/0 zoom, and a visible site/scheme indicator. HTTPS does not by itself prove that a site is trustworthy.
- Bookmarks are only recorded on user action; stored separately in BubblePreview/Shell/bookmarks.json. Common authentication callback addresses are rejected; no automatic browsing history, session URL recording, cookie export, or credential import. Invalid or concurrently changed bookmark storage fails closed.
- Persistent cookies remain under the existing WebView2 profile. This does not establish that any particular login provider supports embedded Chromium. Use the original sign-in method; never evade provider checks or copy authentication cookies. The unsigned developer preview is not yet approved for your real account.
- Downloads, permission prompts and password storage are still disabled. ChatGPT login, file attachments, accessibility, memory, certificate handling, popup lifecycle and update installation need native acceptance. PR #4 remains the Blood-native policy work; this is the transitional Windows shell, not a native Blood rendering engine.

## Find and reopen (0.1.3)

- Ctrl+F (or View → Find in page) opens Bubble's own find bar: the query is trimmed, control characters are dropped and it is capped at 128 characters. Matching is case-insensitive and every match is highlighted. Enter, F3 or Next steps forward; Shift+Enter or Previous steps back; Esc or Close hides the bar and returns focus to the page. The result counter reads "3 of 12" or "No matches".
- Find is scoped to the current document: it stops and closes when you switch tabs or the page navigates. The built-in Chromium find bar is suppressed so only Bubble's bar appears.
- Ctrl+Shift+T (or Browse → Reopen closed tab) reopens the most recently closed page, up to the last 10. The list lives in memory only: it records only pages you closed yourself with Ctrl+W or the Close button, never popups that close themselves, and it is cleared when Bubble exits. Nothing about closed tabs is written to disk.
- Both features need native Windows acceptance: keyboard focus inside a page and inside the find box, SamiOSK, high contrast, and 125/150/200% scaling.
- The same rules now exist as Blood-native policy in `native/lib.blood` (`find_query`, `find_position`, `closed_page_recordable`, `closed_stack_after_push`, `reopen_action`) with Blood VM tests; that policy is not yet wired to the preview (see `native/README.md`).

### Native Windows acceptance (no live credentials)

1. Run the existing CLI tests and start the built preview with a disposable Windows user/profile. Do not mix with Sami's existing profile.
2. From `applications/bubble/tests/popup`, `python -m http.server 8765 --bind 127.0.0.1`. Open http://127.0.0.1:8765/popup.html; check direct user click, same-origin opener message, child closes its own tab, and blocked unsolicited popup. Verify normal browser origin isolation separately with two disposable loopback origins.
3. Save/remove/restart a bookmark; ensure auth callback bookmark and invalid file do not overwrite saved bookmarks. Test keyboard and SamiOSK when focus is inside a page. Test scaling and normal zoom. Open the ChatGPT shortcut only to inspect the public sign-in page; do not enter real credentials.
4. Record build commit, Windows version, WebView2 version, process-tree working set before/after three equivalent tabs, and actual results. Any unsupported sign-in provider is a blocker, not a reason to bypass it.
