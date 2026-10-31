package registry

import "errors"

var (
	ErrPeerNotFound = errors.New("peer not registered")
	ErrInvalidPeer  = errors.New("peer identifier or endpoint is empty")
)
