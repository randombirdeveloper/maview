package registry

import (
	"context"
	"fmt"
	"sync"
	"time"
)

type PeerEntry struct {
	PeerID      string
	Endpoint    string
	UpdatedAt   time.Time
}

type PeerRegistry struct {
	mu    sync.RWMutex
	peers map[string]PeerEntry
}

func NewPeerRegistry() *PeerRegistry {
	return &PeerRegistry{
		peers: make(map[string]PeerEntry),
	}
}

func (r *PeerRegistry) Register(ctx context.Context, peerID string, endpoint string) error {
	if err := ctx.Err(); err != nil {
		return fmt.Errorf("register peer context: %w", err)
	}
	if peerID == "" || endpoint == "" {
		return fmt.Errorf("register peer: %w", ErrInvalidPeer)
	}
	r.mu.Lock()
	defer r.mu.Unlock()
	r.peers[peerID] = PeerEntry{
		PeerID:    peerID,
		Endpoint:  endpoint,
		UpdatedAt: time.Now().UTC(),
	}
	return nil
}

func (r *PeerRegistry) Resolve(ctx context.Context, peerID string) (PeerEntry, error) {
	if err := ctx.Err(); err != nil {
		return PeerEntry{}, fmt.Errorf("resolve peer context: %w", err)
	}
	r.mu.RLock()
	defer r.mu.RUnlock()
	entry, ok := r.peers[peerID]
	if !ok {
		return PeerEntry{}, fmt.Errorf("resolve peer %s: %w", peerID, ErrPeerNotFound)
	}
	return entry, nil
}
