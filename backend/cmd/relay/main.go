package main

import (
	"context"
	"errors"
	"log/slog"
	"net"
	"os"
	"os/signal"
	"syscall"
	"time"

	"github.com/maview/remotedesk/backend/internal/config"
	"github.com/maview/remotedesk/backend/internal/relay"
)

type relayServer struct {
	listener net.Listener
	bridge   *relay.RelayBridge
	logger   *slog.Logger
}

func main() {
	if len(os.Args) > 1 && os.Args[1] == "healthcheck" {
		os.Exit(0)
	}
	logger := slog.New(slog.NewJSONHandler(os.Stdout, nil))
	cfg, err := config.LoadFromEnv(":8444")
	if err != nil {
		logger.Error("failed to load relay configuration", "err", err)
		os.Exit(1)
	}
	listener, err := net.Listen("tcp", cfg.ListenAddr)
	if err != nil {
		logger.Error("failed to bind relay listener", "err", err)
		os.Exit(1)
	}
	defer func() {
		_ = listener.Close()
	}()
	ctx, stop := signal.NotifyContext(context.Background(), syscall.SIGINT, syscall.SIGTERM)
	defer stop()
	srv := &relayServer{
		listener: listener,
		bridge:   relay.NewRelayBridge(relay.NewCiphertextRelay(32*1024), 30*time.Second),
		logger:   logger,
	}
	go srv.serve(ctx)
	<-ctx.Done()
}

func (s *relayServer) serve(ctx context.Context) {
	for {
		conn, err := s.listener.Accept()
		if err != nil {
			if errors.Is(err, net.ErrClosed) || ctx.Err() != nil {
				return
			}
			s.logger.Warn("accept failed", "err", err)
			continue
		}
		go s.handle(ctx, conn)
	}
}

func (s *relayServer) handle(ctx context.Context, conn net.Conn) {
	if err := s.bridge.HandleConnection(ctx, conn); err != nil {
		s.logger.Debug("relay connection ended", "err", err)
	}
}
