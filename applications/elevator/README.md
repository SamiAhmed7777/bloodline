# Elevator — Windows RDP preview 0.1.0

A Windows-native connection manager with original UI, using Windows Remote Desktop Connection (mstsc.exe) as the protocol/session engine. The current application shell is C#/.NET WinForms, not Blood-native yet. It is not a RustDesk protocol client.

## Test on Windows 10/11 x64

Extract the whole ZIP and open Elevator.exe. No installation, administrator rights or default-app changes required. The Windows RDP client must be present. This is an unsigned developer preview: do not bypass Windows security warnings.

On launch, Elevator reads the current user's %APPDATA%\RustDesk\config\peers\*.toml and RustDesk_local.toml favorites. It retains IDs, aliases, reported hostnames, and favorite flags, not passwords, usernames, tokens, credentials or original configuration contents. Imports are read-only; repeated import preserves manually mapped RDP addresses and options. The UI reports what was found and skipped. Cloud-only address books, custom client locations and RustDesk-only relay computers are not guaranteed to appear. IDs are not RDP endpoints. Confirm or enter an authorized computer's RDP hostname/IP and optionally a port before connecting.

Profiles are saved locally in %LOCALAPPDATA%\ElevatorPreview\locations.json. The application generates a password-free .rdp file for the Windows client in the same profile directory. Windows handles the authentication dialog, server certificate validation and normal RDP session capabilities. CredSSP is enabled and a valid server identity is required. Clipboard, local drives, printers, and microphone sharing are off by default; turn them on only for trusted sessions. Display size, multimonitor, sound and RD Gateway are configurable. The native options button opens Windows' full settings editor for the generated RDP file, but those advanced edits are not imported back or persisted in Elevator. No unattended access, scanner, credential import, RDP server, RustDesk tunneling, telemetry or automatic connection.

## Acceptance
- Validate startup and automatic import against your existing RustDesk computer list, without displaying private details in public logs.
- Compare counts and favorites. Restart and refresh; entries must not duplicate.
- Map an approved RDP host, save, restart, confirm mapping persists.
- Connect to a disposable authorized host with a valid server certificate; Windows must ask for credentials and handle the session. No real passwords or identities in test evidence.
- Test keyboard focus, screen scaling, display options, clipboard opt-in, native RDP settings.
- Test denial/cancellation, no unintended redirection; report exact Windows version and result.
- CI tests importer, dedupe, file persistence, address and RDP serialization using synthetic fixtures; live RDP and GUI require Windows desktop acceptance.
