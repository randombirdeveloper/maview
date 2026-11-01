# 🖥️ Maview — Next-Generation Remote Desktop Platform

[![.NET Version](https://img.shields.io/badge/.NET-10.0%20%7C%20C%23%2014-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![UI Framework](https://img.shields.io/badge/UI-Avalonia%2011.2-8A2BE2?logo=avalonia&logoColor=white)](https://avaloniaui.net/)
[![Signaling & Relay](https://img.shields.io/badge/Backend-Go%201.25%20Signaling%20%26%20Relay-00ADD8?logo=go&logoColor=white)](backend/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20%2F%20Hexagonal%20%2F%20Zero--Leak-blue)](docs/)
[![Quality Gate](https://img.shields.io/badge/Analyzers-Roslynator%20%7C%20Meziantou%20%7C%20IDisposable-brightgreen)](Directory.Build.props)
[![Test Suite](https://img.shields.io/badge/Tests-203%20Passed%20(0%20Failures)-success)](tests/)
[![Security](https://img.shields.io/badge/Security-ECDH%20%2B%20AES--256--GCM-red)](src/RemoteDesk.Security/)
[![i18n](https://img.shields.io/badge/i18n-EN%20%7C%20TR-orange)](locales/)
[![License](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

Next-generation high-performance remote desktop application engineered for ultra-low latency, crystal-clear 1:1 screen streaming, native Win32 hardware input simulation, real cursor synchronization, and military-grade end-to-end encrypted transport.

---

## 🌟 Executive Overview

**Maview** is an ultra-modern, cross-platform-ready remote desktop client and server designed to deliver the fluidity, responsiveness, and sharpness of a native workstation across local networks and the public internet.

Unlike legacy remote desktop utilities, Maview enforces strict architectural guarantees, zero-leak memory management, and deterministic resource lifecycles:
- **Crystal-Clear Native Capture**: High-DPI physical coordinate capture with `CAPTUREBLT` support for translucent, layered windows and hardware-accelerated animations. Features dynamic aspect-ratio preservation and persistent GDI surface reuse.
- **Real Win32 Cursor Shape Detection**: Captures authentic remote cursor shapes (Arrow, I-Beam, Hand, Crosshair, Resize, Wait) and hotspots via Win32 `GetCursorInfo`/`LoadCursorW`, synchronizing viewport pointers with zero local rendering lag.
- **Hardware-Level Remote Control**: Dispatches low-level mouse, keyboard, and special session actions (Ctrl+Alt+Del, Win+D, Win+L, Alt+Tab, Task Manager) directly through Win32 `SendInput` hardware simulation with tamper-evident audit logs.
- **Directional E2EE Transport**: Direct P2P encrypted channels authenticated with Elliptic Curve Diffie-Hellman (ECDH P-256) and directional HKDF AES-256-GCM session keys, falling back to a lightweight Go 1.25 signaling and ciphertext relay.
- **Collectible Plugin Host**: Pluggable extensions (in-session encrypted chat, high-speed file transfer) run in isolated, collectible `AssemblyLoadContext` containers that free 100% of managed memory upon unload.

---

## 📸 Visual Showcase

### Connect Workspace & Host Identity
![Connect Workspace Preview](docs/screenshots/workspace-preview.png)

### Live Remote Stage & Hardware Actions Toolbar
![Live Remote Stage Preview](docs/screenshots/live-stage-preview.png)

### Security Center, Unattended Access & Audit Trail
![Security Dashboard Preview](docs/screenshots/security-preview.png)

### Session History & Remote Workstations Catalog
![Session History Catalog Preview](docs/screenshots/history-preview.png)

---

## 🏛️ System Architecture & Modular Design

Maview is designed as a decoupled, clean architecture system where every capability is encapsulated in a dedicated module bounded by strict Roslyn analyzers and architectural constraints:

| Module | Responsibilities & Public Contracts | Status |
| :--- | :--- | :--- |
| **`RemoteDesk.Domain`** | Domain entities, value objects, domain events (`SessionId`, `SessionRecord`, `PeerIdentity`, `LocaleKey`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Application`** | Ports, use cases, session handlers (`SessionHandlerBase`, `IStartSessionHandler`, `ISessionRepository`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Infrastructure`** | SQLite WAL repository, file stores, clock abstractions (`DisposableBase`, `SqliteSessionRepository`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Capture`** | Dynamic geometry screen capture, surface caching (`IFrameSource`, `FrameGeometry`, `ScreenCaptureSurface`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Input`** | Native Win32 cursor capture, SendInput dispatcher (`Win32CursorCapture`, `SendInputHardwareDispatcher`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Transport`** | ECDH P2P transport, signaling client, live telemetry (`ISecureChannel`, `TcpPeerTransportNode`, `SessionTelemetryTracker`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Security`** | Consent gates, single-use pairing codes, audit logs (`ConsentGate`, `PairingCodeValidator`, `SessionPairingGuard`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Sessions`** | History catalog, SHA-256 verified thumbnail cache (`SessionCatalog`, `BoundedThumbnailCache`, `RetentionSweeper`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Localization`**| Zero-allocation bilingual i18n engine (`Localizer`, `LocaleCatalog`, `LocalizationService`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Theming`** | 4-scheme / 5-palette WCAG AA engine (`ThemeService`, `ThemeDefinition`, `IBackgroundScheme`, `IPrimaryPalette`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Extensions.Host`** | Collectible AssemblyLoadContext host (`ExtensionHost`, `ContributionRegistry`, `IExtensionContext`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`RemoteDesk.Desktop`** | Avalonia UI composition root, live stage, floating controls (`MainWindow`, `ActiveSessionController`, `LiveSessionStagePanel`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |
| **`backend (Go)`** | High-concurrency signaling server and ciphertext relay (`Hub`, `PeerRegistry`, `CiphertextRelay`). | ![Implemented](https://img.shields.io/badge/status-implemented-brightgreen) |

---

## ✨ Key Platform Features

### 🖥️ Crystal-Clear Display Quality & Dynamic Scaling
- **Aspect-Ratio Preserving Dynamic Resolution**: Eliminates blur and distorted aspect ratios on 1080p, 1440p, 4K, and ultra-wide monitors.
- **Quality Profiles**: Instant toggle between `Auto` (adaptive), `1:1 Native` (pixel-perfect sharpness), `1080p High`, and `720p Balanced`.
- **GDI Surface Caching (`ScreenCaptureSurface`)**: Retains compatible DCs and bitmaps across frame iterations to eradicate GDI handle exhaustion.
- **Layered Window Capture (`CAPTUREBLT`)**: Captures translucent, alpha-blended windows, tooltips, and animations without black artifacts.
- **Scale Modes**: Smooth switching between `Fit to Window` and `1:1 Original Pixel Size`.

### 🖱️ Real Win32 Native Cursor Synchronization
- **Hardware Cursor Shape Detection**: Automatically inspects the remote OS cursor using `GetCursorInfo` and `LoadCursorW`.
- **Comprehensive Cursor Kinds**: Accurately tracks Arrow, I-Beam, Hand, Crosshair, SizeAll, SizeNS, SizeWE, SizeNESW, SizeNWSE, and Wait states.
- **Zero-Lag Viewport Mapping**: Viewport pointer dynamically morphs to the remote cursor shape with exact hotspot offsets for a local workstation feel.
- **Pointer Feedback**: Visual ripple animations for clicks and coordinate drag tracking.

### ⚡ Instant Control & Special Action Bar
- **OS-Level Shortcuts**: Send privileged hardware combinations without local interception:
  - **Ctrl+Alt+Del**: Unlock Windows lock screens and summon administrative credentials.
  - **Win+D**: Instantly minimize all windows and reveal the desktop.
  - **Win+L**: Securely lock the remote workstation via Win32 `LockWorkStation`.
  - **Alt+Tab**: Cycle active foreground tasks.
  - **Ctrl+Shift+Esc**: Launch the remote Task Manager.
- **Responsive Toolbar & Floating Controls**: Non-overflowing wrap bar with compact chips and full-screen overlay toggle (`F11`).

### 🔐 Military-Grade Security Shield & Auditing
- **Zero-Trust Connection Flow**: Connections require an active 9-digit peer ID, a 5-minute single-use pairing code, and interactive host consent.
- **Directional Encryption**: Ephemeral ECDH key exchange with separate sender and receiver HKDF-SHA256 derived AES-256-GCM encryption streams.
- **Unattended Access Control**: Cryptographically approved peer whitelist stored with Argon2id password hash protection.
- **Tamper-Evident Audit Logging**: All sessions, input injections, and permission changes recorded in immutable NDJSON audit logs (`audit.jsonl`).
- **Secret Masking**: Sensitive tokens, pairing codes, and private keys automatically masked in memory dumps and logs.

### 🎨 4-Scheme / 5-Palette Theming Engine
- **Independent Themes**: 4 background modes (`Dark Gray`, `Dark Slate`, `Light`, `High Contrast`) combined with 5 accent palettes (`Red`, `Blue`, `Emerald`, `Amber`, `Purple`).
- **Contrast Certified**: Automatically validated against WCAG AA standards ($4.5:1$ normal text, $3:1$ large elements).
- **Color Palette Studio**: Live visual theme editor modal allowing real-time accent customization with instant persistence.

### 🔌 Collectible Plugin Architecture
- **In-Session Encrypted Chat**: End-to-end encrypted messaging panel inside the live stage.
- **Secure File Transfer**: Multi-file transmission with progress tracking and integrity validation.
- **True Unload**: Extensions load into isolated, collectible `AssemblyLoadContext` instances; disabling an extension unloads its assemblies and reclaims memory.

### 🌍 Bilingual Engine (EN / TR)
- Full localization parity across English (`en`) and Turkish (`tr`) with zero missing keys, validated by automated reflection parity test suites.

---

## 📋 Technology Stack & Prerequisites

- **Desktop Framework**: [.NET 10 SDK](https://dotnet.microsoft.com/) & C# 14
- **UI Platform**: [Avalonia UI 11.2.3](https://avaloniaui.net/) (XAML / C# Fluent theme)
- **Signaling & Relay Server**: [Go 1.25+](https://golang.org/) (WebSocket TLS 1.3 & ciphertext bridge)
- **Local Persistence**: SQLite 3 (WAL mode, busy timeout, reverse-chronological indexing)
- **OS Integration**: Win32 GDI, User32 `SendInput`, `GetCursorInfo`, `LockWorkStation`
- **Testing & Quality Assurance**: xUnit v3, Shouldly, NetArchTest.Rules, Roslynator, Meziantou.Analyzer, IDisposableAnalyzers

---

## 🚀 Quick Start

### 1. Clone Repository & Setup

```bash
git clone https://github.com/randombirdeveloper/maview.git
cd maview
```

### 2. Build & Run Desktop Application

Use the included `dotnet.cmd` wrapper (which automatically prefers .NET 10 over system runtimes):

```bash
# Build the entire solution
.\dotnet.cmd build

# Run the Maview Desktop Client
.\dotnet.cmd run --project src/RemoteDesk.Desktop/RemoteDesk.Desktop.csproj
```

Alternatively, launch the standalone binary directly from the root `build/` folder:

```bash
.\build\RemoteDesk.Desktop.exe
```

### 3. Run the Go Signaling & Relay Server

```bash
cd backend
go run main.go
```

The signaling server initializes on port `8080` (or `8443` for TLS):
- WebSocket endpoint: `ws://localhost:8080/ws`
- Health check probe: `http://localhost:8080/health`

### 4. Connect to a Remote Peer

1. Launch Maview on both machines.
2. Note your 9-digit **Maview ID** and temporary **Pairing Code** on Host A.
3. On Client B, enter the Host ID and Pairing Code in the **Connect** tab.
4. Click **Start Session** — the live session stage activates with instant hardware control.

---

## 🛠️ Developer Tooling & Verification

Maview enforces strict code quality gates, warning-free compilations, and zero-leak memory boundaries:

```powershell
# Run the complete test suite (203 unit, architecture, leak, and localization tests)
.\dotnet.cmd test

# Run repository rule checks (file length <= 300 lines, zero comments, i18n parity)
powershell -ExecutionPolicy Bypass -File scripts/check-rules.ps1

# Build and copy fresh binaries to the root build/ distribution folder
.\dotnet.cmd build src/RemoteDesk.Desktop/RemoteDesk.Desktop.csproj
```

---

## 📁 Directory Structure

```text
├── backend/                  # Go 1.25 signaling hub, peer registry, and ciphertext relay
│   ├── internal/             # Core signaling, routing, session pairing, and relay hubs
│   └── main.go               # Server entry point
├── build/                    # Portable distribution folder containing RemoteDesk.Desktop.exe
├── extensions/               # Pluggable domain modules
│   ├── RemoteDesk.Extension.Chat/         # In-session real-time encrypted chat
│   └── RemoteDesk.Extension.FileTransfer/ # P2P chunked file transfer
├── locales/                  # Zero-code multilingual dictionary catalogs
│   ├── en/                   # English locale strings
│   └── tr/                   # Turkish locale strings
├── scripts/                  # Architectural compliance and pre-commit automation scripts
│   └── check-rules.ps1       # Rule validator (<=300 lines, no comments, i18n parity)
├── src/                      # Core .NET 10 solution modules
│   ├── RemoteDesk.Domain/                 # Core entities, value objects, domain events
│   ├── RemoteDesk.Application/            # Ports, use cases, session handlers
│   ├── RemoteDesk.Infrastructure/         # SQLite WAL storage, file systems, clocks
│   ├── RemoteDesk.Capture/                # GDI surface reuse, dynamic resolution, CAPTUREBLT
│   ├── RemoteDesk.Input/                  # Real Win32 cursor capture, SendInput dispatcher
│   ├── RemoteDesk.Transport/              # ECDH P2P transport, signaling client, telemetry
│   ├── RemoteDesk.Security/               # Consent gate, pairing codes, audit trail
│   ├── RemoteDesk.Sessions/               # History catalog, verified thumbnails, cache
│   ├── RemoteDesk.Localization/           # Fast bilingual localization service
│   ├── RemoteDesk.Theming/                # 4-scheme / 5-palette WCAG AA theme engine
│   ├── RemoteDesk.Extensions.Abstractions/# Extension interfaces and contribution contracts
│   ├── RemoteDesk.Extensions.Host/        # Collectible AssemblyLoadContext dynamic loader
│   └── RemoteDesk.Desktop/                # Avalonia UI shell, MVVM views, floating stage
└── tests/                    # Comprehensive test projects
    ├── RemoteDesk.Architecture.Tests/     # Clean Architecture boundary verification
    ├── RemoteDesk.Domain.Tests/           # Entity, value object, and domain logic tests
    ├── RemoteDesk.Localization.Tests/     # 100% dictionary key parity tests
    ├── RemoteDesk.Theming.Tests/          # WCAG contrast and palette validation
    ├── RemoteDesk.Sessions.Tests/         # Thumbnail hashing and SQLite history tests
    ├── RemoteDesk.Extensions.Tests/       # Extension host and contribution registry tests
    └── RemoteDesk.Leak.Tests/             # GDI leaks, codec memory pools, screenshot tests
```

---

## 🔒 Security Disclosure

If you identify a potential security vulnerability within Maview, please practice coordinated responsible disclosure by contacting the project maintainers directly or opening a private security advisory. Security reports are reviewed promptly and remediated with immediate patch releases.

---

## 📄 License

This project is open-source software licensed under the [MIT License](LICENSE).
