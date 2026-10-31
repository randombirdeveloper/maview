package config

import (
	"fmt"
	"os"
	"strconv"
	"time"
)

type ServerConfig struct {
	ListenAddr      string
	TLSCertFile     string
	TLSKeyFile      string
	MaxRequestsMin  int
	ShutdownTimeout time.Duration
}

func LoadFromEnv(defaultAddr string) (ServerConfig, error) {
	cfg := ServerConfig{
		ListenAddr:      readEnv("REMOTEDESK_LISTEN_ADDR", defaultAddr),
		TLSCertFile:     readEnv("REMOTEDESK_TLS_CERT_FILE", ""),
		TLSKeyFile:      readEnv("REMOTEDESK_TLS_KEY_FILE", ""),
		MaxRequestsMin:  readEnvInt("REMOTEDESK_RATE_LIMIT_PER_MIN", 60),
		ShutdownTimeout: 10 * time.Second,
	}
	if cfg.ListenAddr == "" {
		return ServerConfig{}, fmt.Errorf("load config: %w", ErrMissingListenAddr)
	}
	if cfg.MaxRequestsMin <= 0 {
		return ServerConfig{}, fmt.Errorf("load config: %w", ErrInvalidRateLimit)
	}
	return cfg, nil
}

func readEnv(key string, fallback string) string {
	val := os.Getenv(key)
	if val == "" {
		return fallback
	}
	return val
}

func readEnvInt(key string, fallback int) int {
	raw := os.Getenv(key)
	if raw == "" {
		return fallback
	}
	parsed, err := strconv.Atoi(raw)
	if err != nil {
		return fallback
	}
	return parsed
}
