package pairing

import "errors"

var (
	ErrPairingExpired = errors.New("pairing code expired or missing")
	ErrPairingInvalid = errors.New("pairing code mismatch")
	ErrRateLimited    = errors.New("pairing rate limit exceeded")
)
