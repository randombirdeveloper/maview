<div align="center">
  <h1>Maview</h1>
  <p>
    <strong>Low-latency remote desktop platform with 1:1 screen streaming, native Win32 hardware input, real cursor sync, and end-to-end encrypted transport.</strong><br />
    <sub>Clean Architecture .NET 10 + Avalonia desktop client paired with a Go 1.25 signaling &amp; ciphertext relay server.</sub>
  </p>

  <br />

  <p align="center">
    <a href="#technology-stack"><img src="https://img.shields.io/badge/.NET_10_%7C_C%23_14-0F172A?style=for-the-badge&logo=dotnet&logoColor=818CF8" alt=".NET 10 and C# 14" height="24" /></a>&nbsp;<a href="#technology-stack"><img src="https://img.shields.io/badge/Avalonia_11.2-0F172A?style=for-the-badge&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjQTc4QkZBIiBzdHJva2Utd2lkdGg9IjIuMiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj48cmVjdCB4PSIyIiB5PSIzIiB3aWR0aD0iMjAiIGhlaWdodD0iMTQiIHJ4PSIyIi8%2BPHBhdGggZD0iTTggMjFoOE0xMiAxN3Y0Ii8%2BPC9zdmc%2B" alt="Avalonia 11.2" height="24" /></a>&nbsp;<a href="#quick-start"><img src="https://img.shields.io/badge/Go_1.25_Relay-0F172A?style=for-the-badge&logo=go&logoColor=38BDF8" alt="Go 1.25 Signaling and Relay" height="24" /></a>&nbsp;<a href="#key-platform-features"><img src="https://img.shields.io/badge/ECDH_%2B_AES--256--GCM-0F172A?style=for-the-badge&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjRjg3MTcxIiBzdHJva2Utd2lkdGg9IjIuMiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj48cGF0aCBkPSJNMTIgMjJzOC00IDgtMTBWNWwtOC0zLTggM3Y3YzAgNiA4IDEwIDggMTB6Ii8%2BPHBhdGggZD0ibTkgMTIgMiAyIDQtNCIvPjwvc3ZnPg%3D%3D" alt="ECDH and AES-256-GCM" height="24" /></a>&nbsp;<a href="#developer-tooling-and-verification"><img src="https://img.shields.io/badge/203_Tests_Passing-0F172A?style=for-the-badge&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjMzREMzk5IiBzdHJva2Utd2lkdGg9IjIuMiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj48cG9seWxpbmUgcG9pbnRzPSIyMCA2IDkgMTcgNCAxMiIvPjwvc3ZnPg%3D%3D" alt="203 Tests Passing" height="24" /></a>&nbsp;<a href="#license"><img src="https://img.shields.io/badge/MIT_License-0F172A?style=for-the-badge&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjMkRENEJGIiBzdHJva2Utd2lkdGg9IjIuMiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj48cGF0aCBkPSJNMjEgOGEyIDIgMCAwIDAtMS0xLjczbC03LTRhMiAyIDAgMCAwLTIgMGwtNyA0QTIgMiAwIDAgMCAzIDh2OGEyIDIgMCAwIDAgMSAxLjczbDcgNGEyIDIgMCAwIDAgMiAwbDctNEEyIDIgMCAwIDAgMjEgMTZaIi8%2BPHBhdGggZD0ibTMuMyA3IDguNyA1IDguNy01TTEyIDIyVjEyIi8%2BPC9zdmc%2B" alt="MIT License" height="24" /></a>
  </p>

  <br />

  <p>
    <sub>
      <a href="#overview">Overview</a> &nbsp;·&nbsp;
      <a href="#visual-showcase">Showcase</a> &nbsp;·&nbsp;
      <a href="#system-architecture">Architecture</a> &nbsp;·&nbsp;
      <a href="#key-platform-features">Features</a> &nbsp;·&nbsp;
      <a href="#quick-start">Quick Start</a> &nbsp;·&nbsp;
      <a href="#developer-tooling-and-verification">Testing</a> &nbsp;·&nbsp;
      <a href="#license">License</a>
    </sub>
  </p>
</div>

<br />

<p align="center">
  <img src="docs/screenshots/workspace-preview.png" alt="Maview Connect Workspace Preview" width="96%" />
</p>

---

## Overview

**Maview** is a modern, cross-platform-ready remote desktop client and server engineered to deliver the responsiveness and sharpness of a local workstation across LANs and the public internet.

- **Crystal-Clear Native Capture:** High-DPI physical coordinate capture with `CAPTUREBLT` support for translucent, layered windows and persistent GDI surface reuse (`ScreenCaptureSurface`) to eliminate handle leaks.
- **Real Win32 Cursor Synchronization:** Captures authentic remote cursor shapes (Arrow, I-Beam, Hand, Crosshair, Resize, Wait) and exact hotspots via `GetCursorInfo` / `LoadCursorW`.
- **Hardware-Level Remote Control:** Dispatches mouse, keyboard, and privileged session actions (`Ctrl+Alt+Del`, `Win+D`, `Win+L`, `Alt+Tab`, `Ctrl+Shift+Esc`) through Win32 `SendInput` with tamper-evident audit logging.
- **Directional E2EE Transport:** Direct P2P encrypted channels using ephemeral ECDH P-256 key exchange and directional HKDF-SHA256 AES-256-GCM session keys, falling back to a lightweight Go 1.25 signaling and ciphertext relay.
- **Collectible Plugin Host:** Pluggable extensions (encrypted in-session chat, chunked file transfer) load inside isolated, collectible `AssemblyLoadContext` containers that reclaim managed memory on unload.

---

## Visual Showcase

<table>
  <tr>
    <td align="center" width="50%">
      <a href="docs/screenshots/live-stage-preview.png"><img src="docs/screenshots/live-stage-preview.png" alt="Live Remote Stage and Hardware Actions Toolbar" width="100%" /></a><br />
      <strong>Live Remote Stage &amp; Hardware Actions</strong><br />
      <sub>1:1 / Fit scaling, quality profiles, real cursor sync &amp; shortcut chips</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/screenshots/security-preview.png"><img src="docs/screenshots/security-preview.png" alt="Security Center, Unattended Access and Audit Trail" width="100%" /></a><br />
      <strong>Security Center &amp; Audit Trail</strong><br />
      <sub>Pairing codes, Argon2id unattended access &amp; NDJSON audit log</sub>
    </td>
  </tr>
</table>

<p align="center">
  <a href="docs/screenshots/history-preview.png"><img src="docs/screenshots/history-preview.png" alt="Session History and Remote Workstations Catalog" width="84%" /></a><br />
  <strong>Session History &amp; Remote Workstations Catalog</strong>
</p>

---

## System Architecture

Maview enforces strict Clean / Hexagonal boundaries validated by `NetArchTest.Rules`, `Roslynator`, `Meziantou.Analyzer`, and `IDisposableAnalyzers`.

| Module | Responsibilities &amp; Public Contracts |
| :--- | :--- |
| **`RemoteDesk.Domain`** | Domain entities, value objects, and domain events (`SessionId`, `SessionRecord`, `PeerIdentity`, `LocaleKey`) |
| **`RemoteDesk.Application`** | Ports, use cases, and session handlers (`SessionHandlerBase`, `IStartSessionHandler`, `ISessionRepository`) |
| **`RemoteDesk.Infrastructure`** | SQLite WAL repository, file stores, and deterministic disposal (`DisposableBase`, `SqliteSessionRepository`) |
| **`RemoteDesk.Capture`** | Dynamic-geometry screen capture and GDI surface caching (`IFrameSource`, `FrameGeometry`, `ScreenCaptureSurface`) |
| **`RemoteDesk.Input`** | Native Win32 cursor capture and hardware input dispatch (`Win32CursorCapture`, `SendInputHardwareDispatcher`) |
| **`RemoteDesk.Transport`** | ECDH P2P transport, signaling client, and live telemetry (`ISecureChannel`, `TcpPeerTransportNode`) |
| **`RemoteDesk.Security`** | Interactive consent gates, single-use pairing codes, and audit logs (`ConsentGate`, `PairingCodeValidator`) |
| **`RemoteDesk.Sessions`** | Session history catalog and SHA-256 verified thumbnail cache (`SessionCatalog`, `BoundedThumbnailCache`) |
| **`RemoteDesk.Localization`** | Zero-allocation bilingual EN / TR localization engine (`Localizer`, `LocaleCatalog`) |
| **`RemoteDesk.Theming`** | 4-scheme / 5-palette WCAG AA theme engine (`ThemeService`, `ThemeDefinition`) |
| **`RemoteDesk.Extensions.Host`** | Collectible `AssemblyLoadContext` host (`ExtensionHost`, `ContributionRegistry`) |
| **`RemoteDesk.Desktop`** | Avalonia 11.2 composition root, live stage, and floating controls (`MainWindow`, `LiveSessionStagePanel`) |
| **`backend` (Go 1.25)** | High-concurrency signaling hub, peer registry, and ciphertext relay (`cmd/signaling`, `cmd/relay`) |

---

## Key Platform Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>Display Quality &amp; Real Cursor Sync</h3>
      <ul>
        <li>Aspect-ratio preserving scaling for 1080p, 1440p, 4K, and ultrawide monitors</li>
        <li>Instant quality profiles: <code>Auto</code>, <code>1:1 Native</code>, <code>1080p High</code>, and <code>720p Balanced</code></li>
        <li><code>CAPTUREBLT</code> translucent window capture and exact Win32 cursor shape &amp; hotspot mirroring</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>Zero-Trust Security &amp; Auditing</h3>
      <ul>
        <li>9-digit peer ID, 5-minute single-use pairing code, and interactive host consent</li>
        <li>Directional ECDH P-256 + HKDF-SHA256 AES-256-GCM encryption streams</li>
        <li>Argon2id-protected unattended access whitelist, secret masking, and immutable <code>audit.jsonl</code> trail</li>
      </ul>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Hardware Shortcuts &amp; Collectibles</h3>
      <ul>
        <li>Privileged OS actions: <code>Ctrl+Alt+Del</code>, <code>Win+D</code>, <code>Win+L</code>, <code>Alt+Tab</code>, <code>Ctrl+Shift+Esc</code>, and <code>F11</code> fullscreen</li>
        <li>Encrypted in-session chat and chunked P2P file transfer extensions</li>
        <li>True memory reclamation via collectible <code>AssemblyLoadContext</code> unload</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>WCAG AA Theming &amp; Bilingual UI</h3>
      <ul>
        <li>4 background schemes (Dark Gray, Dark Slate, Light, High Contrast) × 5 accent palettes</li>
        <li>Automated WCAG AA contrast validation (4.5:1 normal text, 3:1 large UI)</li>
        <li>100% EN / TR localization key parity verified by reflection tests</li>
      </ul>
    </td>
  </tr>
</table>

---

## Technology Stack

- **Desktop Client:** [.NET 10 SDK](https://dotnet.microsoft.com/) · C# 14 · [Avalonia UI 11.2](https://avaloniaui.net/)
- **Signaling &amp; Relay Backend:** [Go 1.25+](https://go.dev/) (WebSocket signaling + ciphertext bridge) · Docker Compose (`docker/compose.dev.yml`)
- **Persistence &amp; OS Integration:** SQLite 3 (WAL mode) · Win32 GDI, User32 `SendInput`, `GetCursorInfo`, `LockWorkStation`
- **Verification:** xUnit v3, Shouldly, NetArchTest.Rules, Roslynator, Meziantou.Analyzer, IDisposableAnalyzers

---

## Quick Start

### 1. Clone &amp; Run the Desktop Client

```powershell
git clone https://github.com/randombirdeveloper/maview.git
cd maview

# Build and launch using the included .NET 10 wrapper
.\dotnet.cmd build
.\dotnet.cmd run --project src/RemoteDesk.Desktop/RemoteDesk.Desktop.csproj
```

### 2. Run the Go Signaling &amp; Relay Services

```bash
cd backend
go run ./cmd/signaling
# In a second terminal (optional ciphertext relay):
go run ./cmd/relay
```

Or spin up the dev stack via Docker Compose:

```bash
docker compose -f docker/compose.dev.yml up --build
```

### 3. Connect to a Remote Peer
1. Launch Maview on both machines.
2. Share the 9-digit **Maview ID** and temporary **Pairing Code** from the host.
3. Enter both in the client **Connect** tab and click **Start Session** to begin encrypted control.

---

## Developer Tooling and Verification

```powershell
# Run all 203 unit, architecture, memory-leak, and localization tests
.\dotnet.cmd test

# Run repository compliance checks (<=300 lines, zero comments, i18n parity)
powershell -ExecutionPolicy Bypass -File scripts/check-rules.ps1

# Run Go backend unit tests
cd backend && go test ./...
```

<details>
  <summary><strong>Directory Structure</strong></summary>

```text
├── backend/                          # Go 1.25 signaling hub, peer registry & ciphertext relay
│   ├── cmd/{signaling,relay}/        # Server entry points
│   └── internal/                     # Config, HTTP API, pairing store, registry, signaling & relay
├── docker/                           # Development Docker Compose stack
├── extensions/                       # Collectible plugin modules (Chat, FileTransfer)
├── locales/{en,tr}/                  # Bilingual dictionary catalogs
├── scripts/                          # Compliance validator (check-rules.ps1)
├── src/                              # 13 Clean Architecture .NET 10 modules
└── tests/                            # Architecture, Domain, Localization, Theming, Sessions, Extensions & Leak suites
```

</details>

---

## Security Disclosure

If you identify a security vulnerability in Maview, please report it responsibly via GitHub Security Advisories or by contacting the maintainer directly.

---

## License

Released under the [MIT License](LICENSE).
