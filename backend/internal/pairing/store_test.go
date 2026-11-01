package pairing_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/maview/remotedesk/backend/internal/pairing"
)

func TestPairingStore_IssueAndRedeem_Success(t *testing.T) {
	ctx := context.Background()
	store := pairing.NewPairingStore(3)
	req := pairing.IssueRequest{
		PeerID:  "peer-a",
		RawCode: "712-834-190",
		TTL:     time.Minute,
	}
	if err := store.Issue(ctx, req); err != nil {
		t.Fatalf("issue failed: %v", err)
	}
	if err := store.Redeem(ctx, "peer-a", "712-834-190"); err != nil {
		t.Fatalf("redeem failed: %v", err)
	}
	if err := store.Redeem(ctx, "peer-a", "712-834-190"); !errors.Is(err, pairing.ErrPairingExpired) {
		t.Errorf("expected ErrPairingExpired on second redeem, got %v", err)
	}
}

func TestPairingStore_RedeemInvalidCode_RateLimits(t *testing.T) {
	ctx := context.Background()
	store := pairing.NewPairingStore(2)
	req := pairing.IssueRequest{
		PeerID:  "peer-b",
		RawCode: "111-222-333",
		TTL:     time.Minute,
	}
	_ = store.Issue(ctx, req)
	if err := store.Redeem(ctx, "peer-b", "wrong-code"); !errors.Is(err, pairing.ErrPairingInvalid) {
		t.Fatalf("expected ErrPairingInvalid, got %v", err)
	}
	if err := store.Redeem(ctx, "peer-b", "wrong-again"); !errors.Is(err, pairing.ErrPairingInvalid) {
		t.Fatalf("expected ErrPairingInvalid, got %v", err)
	}
	if err := store.Redeem(ctx, "peer-b", "111-222-333"); !errors.Is(err, pairing.ErrRateLimited) {
		t.Fatalf("expected ErrRateLimited, got %v", err)
	}
}

func TestPairingStore_RedeemExpired_ReturnsError(t *testing.T) {
	ctx := context.Background()
	store := pairing.NewPairingStore(3)
	req := pairing.IssueRequest{
		PeerID:  "peer-c",
		RawCode: "999-888-777",
		TTL:     -time.Second,
	}
	_ = store.Issue(ctx, req)
	if err := store.Redeem(ctx, "peer-c", "999-888-777"); !errors.Is(err, pairing.ErrPairingExpired) {
		t.Fatalf("expected ErrPairingExpired, got %v", err)
	}
}
