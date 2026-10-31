package config

import "errors"

var (
	ErrMissingListenAddr = errors.New("listen address is required")
	ErrInvalidRateLimit  = errors.New("rate limit must be positive")
)
