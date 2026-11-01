package relay

import (
	"context"
	"errors"
	"fmt"
	"io"
	"net"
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
	subCtx, cancel := context.WithCancel(ctx)
	defer cancel()
	go r.watchContext(subCtx, left, right)
	var wg sync.WaitGroup
	errCh := make(chan error, 2)
	wg.Add(2)
	go func() {
		defer wg.Done()
		errCh <- r.copyStream(right, left)
		cancel()
	}()
	go func() {
		defer wg.Done()
		errCh <- r.copyStream(left, right)
		cancel()
	}()
	wg.Wait()
	close(errCh)
	return r.drainErrors(errCh)
}

func (r *CiphertextRelay) watchContext(ctx context.Context, left any, right any) {
	<-ctx.Done()
	closeIfPossible(left)
	closeIfPossible(right)
}

func (r *CiphertextRelay) drainErrors(errCh <-chan error) error {
	for err := range errCh {
		if err != nil && !errors.Is(err, net.ErrClosed) && !errors.Is(err, io.EOF) && !errors.Is(err, io.ErrClosedPipe) {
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

func closeIfPossible(stream any) {
	if closer, ok := stream.(io.Closer); ok {
		_ = closer.Close()
	}
}
