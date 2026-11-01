package signaling

import (
	"context"
	"fmt"
	"sync"
)

type Envelope struct {
	Kind       string `json:"kind"`
	SourcePeer string `json:"sourcePeer"`
	TargetPeer string `json:"targetPeer"`
	Payload    string `json:"payload"`
}

type Hub struct {
	mu        sync.Mutex
	mailboxes map[string]chan Envelope
	capacity  int
}

func NewHub(capacity int) *Hub {
	return &Hub{
		mailboxes: make(map[string]chan Envelope),
		capacity:  capacity,
	}
}

func (h *Hub) Route(ctx context.Context, env Envelope) error {
	if err := ctx.Err(); err != nil {
		return fmt.Errorf("route envelope context: %w", err)
	}
	if env.Kind == "" || env.SourcePeer == "" || env.TargetPeer == "" {
		return fmt.Errorf("route envelope: %w", ErrEmptyEnvelope)
	}
	ch := h.ensureMailbox(env.TargetPeer)
	select {
	case ch <- env:
		return nil
	case <-ctx.Done():
		return fmt.Errorf("route envelope canceled: %w", ctx.Err())
	default:
		return fmt.Errorf("route envelope to %s: %w", env.TargetPeer, ErrQueueFull)
	}
}

func (h *Hub) Dequeue(ctx context.Context, peerID string) (Envelope, error) {
	ch := h.ensureMailbox(peerID)
	select {
	case env := <-ch:
		return env, nil
	case <-ctx.Done():
		return Envelope{}, fmt.Errorf("dequeue envelope: %w", ctx.Err())
	}
}

func (h *Hub) Unregister(peerID string) {
	h.mu.Lock()
	defer h.mu.Unlock()
	delete(h.mailboxes, peerID)
}

func (h *Hub) ensureMailbox(peerID string) chan Envelope {
	h.mu.Lock()
	defer h.mu.Unlock()
	ch, ok := h.mailboxes[peerID]
	if !ok {
		ch = make(chan Envelope, h.capacity)
		h.mailboxes[peerID] = ch
	}
	return ch
}
