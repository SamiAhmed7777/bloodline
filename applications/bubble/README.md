# Bubble — Windows preview 0.1.0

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
