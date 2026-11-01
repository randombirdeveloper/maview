package relay

import (
	"context"
	"fmt"
	"net"
	"strings"
	"sync"
	"time"
)

type pendingSession struct {
	conn net.Conn
	done chan struct{}
}

type RelayBridge struct {
	mu      sync.Mutex
	pending map[string]*pendingSession
	relay   *CiphertextRelay
	timeout time.Duration
}

func NewRelayBridge(relay *CiphertextRelay, timeout time.Duration) *RelayBridge {
	return &RelayBridge{
		pending: make(map[string]*pendingSession),
		relay:   relay,
		timeout: timeout,
	}
}

func (b *RelayBridge) HandleConnection(ctx context.Context, conn net.Conn) error {
	token, err := b.readToken(conn)
	if err != nil {
		_ = conn.Close()
		return fmt.Errorf("handshake token: %w", err)
	}
	b.mu.Lock()
	existing, found := b.pending[token]
	if !found {
		return b.waitPartner(ctx, conn, token)
	}
	delete(b.pending, token)
	b.mu.Unlock()
	return b.bridgeSessions(ctx, conn, existing)
}

func (b *RelayBridge) bridgeSessions(ctx context.Context, conn net.Conn, existing *pendingSession) error {
	defer func() {
		_ = conn.Close()
		_ = existing.conn.Close()
		close(existing.done)
	}()
	return b.relay.PipeBidirectional(ctx, conn, existing.conn)
}

func (b *RelayBridge) waitPartner(ctx context.Context, conn net.Conn, token string) error {
	session := &pendingSession{
		conn: conn,
		done: make(chan struct{}),
	}
	b.pending[token] = session
	b.mu.Unlock()
	select {
	case <-session.done:
		return nil
	case <-time.After(b.timeout):
		b.cleanupPending(token, conn)
		return fmt.Errorf("relay wait timeout: %w", ErrNilStream)
	case <-ctx.Done():
		b.cleanupPending(token, conn)
		return fmt.Errorf("relay context: %w", ctx.Err())
	}
}

func (b *RelayBridge) cleanupPending(token string, conn net.Conn) {
	b.mu.Lock()
	defer b.mu.Unlock()
	if session, ok := b.pending[token]; ok && session.conn == conn {
		delete(b.pending, token)
		_ = conn.Close()
	}
}

func (b *RelayBridge) readToken(conn net.Conn) (string, error) {
	_ = conn.SetReadDeadline(time.Now().Add(b.timeout))
	defer func() {
		_ = conn.SetReadDeadline(time.Time{})
	}()
	var sb strings.Builder
	buf := make([]byte, 1)
	for {
		if _, err := conn.Read(buf); err != nil {
			return "", err
		}
		if buf[0] == '\n' {
			break
		}
		if buf[0] != '\r' {
			sb.WriteByte(buf[0])
		}
		if sb.Len() > 256 {
			return "", fmt.Errorf("token too long: %w", ErrNilStream)
		}
	}
	token := strings.TrimSpace(sb.String())
	if token == "" {
		return "", fmt.Errorf("empty token: %w", ErrNilStream)
	}
	return token, nil
}
