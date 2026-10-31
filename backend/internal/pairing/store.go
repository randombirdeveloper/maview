package pairing

import (
	"context"
	"crypto/sha256"
	"crypto/subtle"
	"fmt"
	"sync"
	"time"
)

type hashedTicket struct {
	digest    [32]byte
	expiresAt time.Time
	attempts  int
}

type PairingStore struct {
	mu         sync.Mutex
	tickets    map[string]hashedTicket
	maxRetries int
}

func NewPairingStore(maxRetries int) *PairingStore {
	return &PairingStore{
		tickets:    make(map[string]hashedTicket),
		maxRetries: maxRetries,
	}
}

func (s *PairingStore) Issue(ctx context.Context, peerID string, rawCode string, ttl time.Duration) error {
	if err := ctx.Err(); err != nil {
		return fmt.Errorf("issue pairing code: %w", err)
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	s.tickets[peerID] = hashedTicket{
		digest:    sha256.Sum256([]byte(rawCode)),
		expiresAt: time.Now().UTC().Add(ttl),
		attempts:  0,
	}
	return nil
}

func (s *PairingStore) Redeem(ctx context.Context, peerID string, candidate string) error {
	if err := ctx.Err(); err != nil {
		return fmt.Errorf("redeem pairing code: %w", err)
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	ticket, ok := s.tickets[peerID]
	if !ok || time.Now().UTC().After(ticket.expiresAt) {
		delete(s.tickets, peerID)
		return fmt.Errorf("redeem for peer: %w", ErrPairingExpired)
	}
	if ticket.attempts >= s.maxRetries {
		return fmt.Errorf("redeem for peer: %w", ErrRateLimited)
	}
	candidateHash := sha256.Sum256([]byte(candidate))
	if subtle.ConstantTimeCompare(ticket.digest[:], candidateHash[:]) != 1 {
		ticket.attempts++
		s.tickets[peerID] = ticket
		return fmt.Errorf("redeem for peer: %w", ErrPairingInvalid)
	}
	delete(s.tickets, peerID)
	return nil
}
