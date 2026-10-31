---
name: remote-sessions
description: Legal consent-based remote desktop behavior for RemoteDesk, including pairing, consent, capture, input, encrypted transport, audit, and session history with per-session thumbnails. Use when working on connections, session lifecycle, the session list, thumbnails, or legal and safety requirements.
---

# Remote Sessions

RemoteDesk is a legitimate remote support and access product in the TeamViewer and AnyDesk category. This skill defines how sessions work, how they stay lawful, and how history is stored without ever mixing sessions up.

## 1. Legal and safety requirements (permanent)

1. Consent first. A session starts only after the controlled user accepts, or after the machine owner has configured unattended access with a password or approved device list.
2. Always visible. While a session is active, the controlled machine shows a persistent indicator with the peer name and a one-click disconnect. It cannot be hidden by settings or extensions.
3. No stealth. No hidden install, no process hiding, no silent autostart without the owner's configuration, no antivirus evasion, no remote activation without consent.
4. Encrypted. TLS 1.3 minimum. End-to-end session keys with forward secrecy. Certificate pinning for the backend.
5. Revocable. The controlled user can end or restrict a session at any time. Revocation stops capture and input immediately.
6. Audited. Start, end, consent decision, permission change, file transfer, and clipboard use are logged locally.
7. Minimal data. Frames are not stored. Only the session thumbnail (if enabled) is saved.
8. Transparent installation. Installer, uninstaller, and autostart entries are standard and visible.

An agent receiving a request that breaks this list refuses it and notes the refusal in `MEMORY.md`.

## 2. Session flow

```
Host starts agent -> gets ID and one-time code
Viewer enters ID -> signaling -> Host shows consent prompt
Host accepts (or unattended policy allows) -> key exchange -> secure channel
Capture frames -> encode -> send -> Viewer decodes -> input events return
End by either side -> audit entry -> thumbnail finalized -> history record saved
```

Codes are single use and expire. Failed attempts are rate limited and audited.

## 3. Module layout

```
RemoteDesk.Security/
  Consent/IConsentGate.cs
  Consent/ConsentPrompt.cs
  Consent/UnattendedAccessPolicy.cs
  Pairing/PairingCodeGenerator.cs
  Pairing/PairingCodeValidator.cs
  Audit/IAuditLog.cs
  Audit/AuditEntry.cs
  Audit/FileAuditLog.cs
  Indicator/ISessionIndicator.cs

RemoteDesk.Capture/
  IFrameSource.cs
  FramePool.cs
  FrameLease.cs
  Backends/ (one class per platform backend)

RemoteDesk.Input/
  IInputInjector.cs
  Backends/ (one class per platform backend)

RemoteDesk.Transport/
  ISecureChannel.cs
  SignalingClient.cs
  KeyExchange/
  Codecs/
  Streams/

RemoteDesk.Sessions/
  Catalog/
  Thumbnails/
  Retention/
```

Platform backends are separate classes behind one interface, selected by a factory. Unused backends are not loaded.

## 4. Session history without mixing

The history list must never attach the wrong image or details to a session. Design rules:

- Identity: every session has a `SessionId` (GUID version 7, time-ordered). It is generated once at session start and never reused.
- Record: `SessionRecord` holds `SessionId`, peer identity, direction, start, end, and `ThumbnailRef`.
- Thumbnail location is derived from the id, never from list position or timestamp:

```
{appdata}/RemoteDesk/sessions/{sessionId}/
  record.json
  thumbnail.webp
  thumbnail.sha256
```

- `ThumbnailPathResolver` is the only class that builds these paths. It takes a `SessionId` and returns a `ThumbnailPath`. No string concatenation elsewhere.
- Metadata is stored in SQLite with `SessionId` as primary key. The thumbnail table or files reference the same id with a foreign key.
- View models bind by `SessionId`. Item lookups use dictionary access by id. Index-based lookup into a list that can be re-sorted or filtered is forbidden.
- Thumbnail integrity: write to a temp file, compute SHA-256, move atomically, then store the hash. On read, a hash mismatch shows a placeholder instead of a wrong or corrupt image.
- Concurrency: sessions that end at the same moment get separate directories, so writes cannot collide.
- Sorting and filtering change only the order of rows, never the id-to-thumbnail mapping.
- Deleting a session deletes only its folder and row inside one transaction.

## 5. Thumbnail pipeline

1. During the session, the capture loop keeps one small downscaled buffer of the latest frame (for example 320 by 180), not full frames.
2. At session end, `ThumbnailEncoder` encodes that buffer to WebP.
3. `ThumbnailStore.SaveAsync(sessionId, image)` writes through the resolver, verifies the hash, and returns a `ThumbnailRef`.
4. Sensitive content: the user can disable thumbnails globally or per peer. Thumbnails are encrypted at rest with a per-install key held in the OS credential store.
5. The viewer side stores the viewer's own capture of the remote screen. The host side stores no remote content (it records only metadata and, optionally, a thumbnail of its own screen the user can disable).
6. Retention policy (default 90 days, configurable) removes old sessions and their thumbnails together.

Listing:
- The list is virtualized. Thumbnails load when a row becomes visible and are disposed when it leaves the viewport.
- An LRU cache bounded by bytes holds decoded thumbnails and disposes evicted ones.
- The row shows peer name, direction, date, duration, and the thumbnail, all formatted through i18n formatters.

## 6. Capture and input

- Capture uses dirty-rectangle updates. Unchanged regions are not re-sent.
- Frames come from `FramePool` as `FrameLease` objects. See `skills/memory-safety/SKILL.md`.
- Adaptive bitrate responds to measured bandwidth and latency.
- Input events are validated against the granted permission (view only, control, file transfer).
- Control is disabled while the consent gate is in a revoked state.
- Secure desktop and privacy mode (blank host screen) require explicit opt-in on the host.

## 7. Transport

- Signaling: WebSocket over TLS to the Go backend. The backend only introduces peers and relays when direct connection fails.
- Media and input: direct encrypted channel when possible, relay as fallback. The relay sees only ciphertext.
- Keys: ephemeral key exchange per session. No long-lived session keys.
- Reconnect: short grace window, same `SessionId`, consent remains valid only while the channel identity matches.

## 8. Error and consent messages

All messages shown to the user use i18n keys from `security.json` and `sessions.json`. Examples of keys: `security.consent.prompt`, `security.consent.deny`, `security.indicator.active`, `sessions.error.peer_unreachable`.

## 9. Tests

See `skills/testing/SKILL.md`. Required for this area:
- Consent required before capture starts.
- Revocation halts capture and input.
- Indicator state follows session state and cannot be suppressed.
- Pairing codes are single use and expire.
- Thumbnail path derives from `SessionId` only.
- Same-instant sessions keep separate thumbnails.
- Corrupt thumbnail yields placeholder, not another session's image.
- Retention deletes session row and files together.
- Frame leases are returned on session close.

## 10. Review checklist

- [ ] Consent and indicator cannot be bypassed.
- [ ] No secrets, codes, or pixels in logs.
- [ ] History keyed by `SessionId` end to end.
- [ ] Thumbnails written atomically with hash.
- [ ] No per-frame allocation, leases disposed.
- [ ] All text from i18n, all colors from tokens.
