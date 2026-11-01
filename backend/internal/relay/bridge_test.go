package relay_test

import (
	"context"
	"net"
	"testing"
	"time"

	"github.com/maview/remotedesk/backend/internal/relay"
)

func TestRelayBridge_MatchesAndPipes(t *testing.T) {
	ctx, cancel := context.WithTimeout(context.Background(), time.Second)
	defer cancel()
	bridge := relay.NewRelayBridge(relay.NewCiphertextRelay(1024), 500*time.Millisecond)
	peer1Client, peer1Server := net.Pipe()
	peer2Client, peer2Server := net.Pipe()
	go func() {
		_ = bridge.HandleConnection(ctx, peer1Server)
	}()
	go func() {
		_ = bridge.HandleConnection(ctx, peer2Server)
	}()
	go func() {
		_, _ = peer1Client.Write([]byte("session-xyz\n"))
		_, _ = peer1Client.Write([]byte("hello"))
	}()
	go func() {
		_, _ = peer2Client.Write([]byte("session-xyz\n"))
		_, _ = peer2Client.Write([]byte("world"))
	}()
	buf1 := make([]byte, 5)
	buf2 := make([]byte, 5)
	_, _ = peer1Client.Read(buf1)
	_, _ = peer2Client.Read(buf2)
	_ = peer1Client.Close()
	_ = peer2Client.Close()
	if string(buf1) != "world" || string(buf2) != "hello" {
		t.Errorf("unexpected piped data: buf1=%s, buf2=%s", string(buf1), string(buf2))
	}
}

func TestRelayBridge_TimeoutWithoutPartner(t *testing.T) {
	ctx := context.Background()
	bridge := relay.NewRelayBridge(relay.NewCiphertextRelay(1024), 50*time.Millisecond)
	client, server := net.Pipe()
	defer func() {
		_ = client.Close()
	}()
	go func() {
		_, _ = client.Write([]byte("lonely-token\n"))
	}()
	err := bridge.HandleConnection(ctx, server)
	if err == nil {
		t.Fatalf("expected timeout error")
	}
}
