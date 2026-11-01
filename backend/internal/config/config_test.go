package config_test

import (
	"testing"
	"time"

	"github.com/maview/remotedesk/backend/internal/config"
)

func TestLoadFromEnv_DefaultValues(t *testing.T) {
	cfg, err := config.LoadFromEnv(":8443")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if cfg.ListenAddr != ":8443" {
		t.Errorf("expected :8443, got %s", cfg.ListenAddr)
	}
	if cfg.MaxRequestsMin != 60 {
		t.Errorf("expected 60, got %d", cfg.MaxRequestsMin)
	}
	if cfg.ShutdownTimeout != 10*time.Second {
		t.Errorf("expected 10s, got %v", cfg.ShutdownTimeout)
	}
}

func TestLoadFromEnv_InvalidRateLimit(t *testing.T) {
	t.Setenv("REMOTEDESK_RATE_LIMIT_PER_MIN", "-5")
	_, err := config.LoadFromEnv(":8443")
	if err == nil {
		t.Fatalf("expected error for negative rate limit")
	}
}
