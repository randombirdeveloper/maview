---
name: go-backend-docker
description: Go backend and Docker rules for RemoteDesk. Use when the project needs a server such as signaling, relay, device registry, or authentication, and when writing Dockerfiles, Compose files, or backend tests.
---

# Go Backend and Docker

The desktop application is C# .NET. A backend exists only when a feature cannot work peer to peer. Typical needs: signaling, relay fallback, device registry, pairing code issuing, update manifest.

Do not create the backend until a feature requires it. Record the decision in `MEMORY.md` first.

## 1. Go standards

- Go 1.25 or newer. Standard library first. Add a dependency only with a recorded reason.
- Same project rules as C#: no comments, no file over 300 lines, one responsibility per package and file.
- No `init()` side effects, no global mutable state, no package-level singletons.
- Interfaces are defined by the consumer, small, and named for the role.
- Errors are wrapped with `fmt.Errorf("context: %w", err)`. Sentinel errors live in an `errors.go` per package.
- Every blocking call accepts `context.Context` as the first parameter.
- Goroutines have an owner, a stop signal, and are awaited with `errgroup` or `sync.WaitGroup`.
- Channels are bounded. Senders select on `ctx.Done()`.

## 2. Layout

```
backend/
  go.mod
  cmd/
    signaling/main.go
    relay/main.go
  internal/
    config/
    auth/
    pairing/
    signaling/
    relay/
    registry/
    transport/
    observability/
    httpapi/
  migrations/
  Dockerfile
```

`main.go` only wires dependencies and starts the server. All logic is in `internal`.

## 3. Memory and leaks in Go

- Use `sync.Pool` for relay buffers. Reset before returning to the pool.
- Close every `io.Closer` with `defer` right after creation.
- Stop `time.Ticker` and `time.Timer`.
- Never leave a goroutine blocked on a channel nobody reads.
- Relay copies with fixed size buffers (`io.CopyBuffer`), never `io.ReadAll` on a stream.
- Enable `net/http/pprof` on an internal-only port. Check goroutine count and heap in soak tests.
- Tests use `goleak.VerifyNone(t)` in `TestMain`.

## 4. Security

- TLS 1.3 only. Strict cipher defaults from the standard library.
- Rate limit pairing and signaling by IP and by device id.
- Pairing codes are single use, short lived, and stored hashed.
- The relay forwards ciphertext only and cannot read session content.
- Secrets come from environment variables or a secret store, never from files in the repository.
- Structured JSON logs without secrets, codes, or peer content.
- Graceful shutdown: stop accepting, drain sessions within a timeout, close.

## 5. Tests

- Table-driven tests with `testing` and `testify`.
- Each test covers one behavior. No duplicate coverage across packages.
- Integration tests use Testcontainers or Compose.
- Fuzz tests for message parsers.
- Race detector in CI: `go test -race ./...`.
- `go vet`, `staticcheck`, `golangci-lint` clean.

## 6. Docker

Dockerfile rules:
- Multi-stage build, final image is distroless or scratch based.
- Run as non-root.
- Pin base image versions by digest or exact tag.
- Copy only what the build needs, with a strict `.dockerignore`.
- Health check endpoint and `HEALTHCHECK` instruction.
- No secrets in layers.

```dockerfile
FROM golang:1.25 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /out/signaling ./cmd/signaling

FROM gcr.io/distroless/static-debian12:nonroot
COPY --from=build /out/signaling /signaling
USER nonroot:nonroot
EXPOSE 8443
ENTRYPOINT ["/signaling"]
```

Compose for local development:
```yaml
services:
  signaling:
    build: ./backend
    ports:
      - "8443:8443"
    environment:
      REMOTEDESK_TLS_CERT_FILE: /run/secrets/tls_cert
      REMOTEDESK_TLS_KEY_FILE: /run/secrets/tls_key
    secrets:
      - tls_cert
      - tls_key
    healthcheck:
      test: ["CMD", "/signaling", "healthcheck"]
      interval: 10s
      timeout: 3s
      retries: 3
    restart: unless-stopped

secrets:
  tls_cert:
    file: ./docker/dev/tls.crt
  tls_key:
    file: ./docker/dev/tls.key
```

Compose and Dockerfile files obey the 300 line limit. Split into `compose.dev.yml`, `compose.test.yml` when needed.

## 7. Review checklist

- [ ] Backend was actually required, decision logged.
- [ ] Packages small, files under 300 lines, no comments.
- [ ] Contexts and goroutine lifetimes handled.
- [ ] Leak test with goleak passes.
- [ ] Image is multi-stage, non-root, minimal.
- [ ] No secrets in code, logs, or image layers.
