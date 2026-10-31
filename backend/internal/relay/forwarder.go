package relay

import (
	"context"
	"fmt"
	"io"
	"sync"
)

type CiphertextRelay struct {
	pool sync.Pool
}

func NewCiphertextRelay(bufferSize int) *CiphertextRelay {
	return &CiphertextRelay{
		pool: sync.Pool{
			New: func() any {
				buf := make([]byte, bufferSize)
				return &buf
			},
		},
	}
}

func (r *CiphertextRelay) PipeBidirectional(ctx context.Context, left io.ReadWriter, right io.ReadWriter) error {
	if err := ctx.Err(); err != nil {
		return fmt.Errorf("relay context: %w", err)
	}
	if left == nil || right == nil {
		return fmt.Errorf("relay streams: %w", ErrNilStream)
	}
	var wg sync.WaitGroup
	errCh := make(chan error, 2)
	wg.Add(2)
	go func() {
		defer wg.Done()
		errCh <- r.copyStream(right, left)
	}()
	go func() {
		defer wg.Done()
		errCh <- r.copyStream(left, right)
	}()
	wg.Wait()
	close(errCh)
	for err := range errCh {
		if err != nil {
			return fmt.Errorf("relay pipe: %w", err)
		}
	}
	return nil
}

func (r *CiphertextRelay) copyStream(dst io.Writer, src io.Reader) error {
	bufPtr := r.pool.Get().(*[]byte)
	buf := *bufPtr
	defer func() {
		clear(buf)
		r.pool.Put(bufPtr)
	}()
	_, err := io.CopyBuffer(dst, src, buf)
	return err
}
