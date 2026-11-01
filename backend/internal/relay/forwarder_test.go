package relay_test

import (
	"context"
	"errors"
	"net"
	"testing"
	"time"

	"github.com/maview/remotedesk/backend/internal/relay"
)

func TestCiphertextRelay_PipeBidirectional(t *testing.T) {
	ctx, cancel := context.WithTimeout(context.Background(), time.Second)
	defer cancel()
	relayPipe := relay.NewCiphertextRelay(1024)
	leftA, leftB := net.Pipe()
	rightA, rightB := net.Pipe()
	defer func() {
		_ = leftA.Close()
		_ = rightB.Close()
	}()
	errCh := make(chan error, 1)
	go func() {
		errCh <- relayPipe.PipeBidirectional(ctx, leftB, rightA)
	}()
	go func() {
		_, _ = leftA.Write([]byte("ping"))
		buf := make([]byte, 4)
		_, _ = leftA.Read(buf)
		_ = leftA.Close()
	}()
	buf := make([]byte, 4)
	_, _ = rightB.Read(buf)
	_, _ = rightB.Write([]byte("pong"))
	_ = rightB.Close()
	err := <-errCh
	if err != nil {
		t.Fatalf("unexpected pipe error: %v", err)
	}
}

func TestCiphertextRelay_NilStream_ReturnsError(t *testing.T) {
	ctx := context.Background()
	relayPipe := relay.NewCiphertextRelay(1024)
	err := relayPipe.PipeBidirectional(ctx, nil, nil)
	if !errors.Is(err, relay.ErrNilStream) {
		t.Errorf("expected ErrNilStream, got %v", err)
	}
}
