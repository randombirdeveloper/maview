package signaling

import "errors"

var (
	ErrQueueFull     = errors.New("signaling queue is full")
	ErrEmptyEnvelope = errors.New("signaling envelope is incomplete")
)
