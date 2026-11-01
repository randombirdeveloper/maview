package signaling_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/maview/remotedesk/backend/internal/signaling"
)

func TestHub_RouteAndDequeue(t *testing.T) {
	ctx := context.Background()
	hub := signaling.NewHub(4)
	env := signaling.Envelope{
		Kind:       "OFFER",
		SourcePeer: "peer-1",
		TargetPeer: "peer-2",
		Payload:    "ECDH-KEY",
	}
	if err := hub.Route(ctx, env); err != nil {
		t.Fatalf("route failed: %v", err)
	}
	received, err := hub.Dequeue(ctx, "peer-2")
	if err != nil {
		t.Fatalf("dequeue failed: %v", err)
	}
	if received != env {
		t.Errorf("expected %+v, got %+v", env, received)
	}
}

func TestHub_RouteInvalidEnvelope_ReturnsError(t *testing.T) {
	ctx := context.Background()
	hub := signaling.NewHub(4)
	invalid := signaling.Envelope{Kind: "OFFER", SourcePeer: ""}
	if err := hub.Route(ctx, invalid); !errors.Is(err, signaling.ErrEmptyEnvelope) {
		t.Errorf("expected ErrEmptyEnvelope, got %v", err)
	}
}

func TestHub_RouteQueueFull_ReturnsError(t *testing.T) {
	ctx := context.Background()
	hub := signaling.NewHub(1)
	env := signaling.Envelope{Kind: "KIND", SourcePeer: "A", TargetPeer: "B"}
	_ = hub.Route(ctx, env)
	if err := hub.Route(ctx, env); !errors.Is(err, signaling.ErrQueueFull) {
		t.Errorf("expected ErrQueueFull, got %v", err)
	}
}

func TestHub_DequeueCanceled_ReturnsError(t *testing.T) {
	ctx, cancel := context.WithTimeout(context.Background(), 20*time.Millisecond)
	defer cancel()
	hub := signaling.NewHub(4)
	_, err := hub.Dequeue(ctx, "empty-peer")
	if err == nil {
		t.Fatalf("expected error on canceled context")
	}
}
