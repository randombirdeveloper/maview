package registry_test

import (
	"context"
	"errors"
	"testing"

	"github.com/maview/remotedesk/backend/internal/registry"
)

func TestPeerRegistry_RegisterAndResolve(t *testing.T) {
	ctx := context.Background()
	reg := registry.NewPeerRegistry()
	err := reg.Register(ctx, "peer-100", "127.0.0.1:49180")
	if err != nil {
		t.Fatalf("register failed: %v", err)
	}
	entry, err := reg.Resolve(ctx, "peer-100")
	if err != nil {
		t.Fatalf("resolve failed: %v", err)
	}
	if entry.PeerID != "peer-100" || entry.Endpoint != "127.0.0.1:49180" {
		t.Errorf("unexpected entry: %+v", entry)
	}
}

func TestPeerRegistry_ResolveUnknownPeer_ReturnsError(t *testing.T) {
	ctx := context.Background()
	reg := registry.NewPeerRegistry()
	_, err := reg.Resolve(ctx, "unknown-peer")
	if !errors.Is(err, registry.ErrPeerNotFound) {
		t.Fatalf("expected ErrPeerNotFound, got %v", err)
	}
}

func TestPeerRegistry_RegisterInvalidInput_ReturnsError(t *testing.T) {
	ctx := context.Background()
	reg := registry.NewPeerRegistry()
	if err := reg.Register(ctx, "", "endpoint"); !errors.Is(err, registry.ErrInvalidPeer) {
		t.Errorf("expected ErrInvalidPeer, got %v", err)
	}
	if err := reg.Register(ctx, "peer", ""); !errors.Is(err, registry.ErrInvalidPeer) {
		t.Errorf("expected ErrInvalidPeer, got %v", err)
	}
}
