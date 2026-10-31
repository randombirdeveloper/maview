package main

import (
	"context"
	"log/slog"
	"net"
	"os"
	"os/signal"
	"syscall"

	"github.com/maview/remotedesk/backend/internal/config"
	"github.com/maview/remotedesk/backend/internal/relay"
)

func main() {
	logger := slog.New(slog.NewJSONHandler(os.Stdout, nil))
	cfg, err := config.LoadFromEnv(":8444")
	if err != nil {
		logger.Error("failed to load relay configuration", "err", err)
		os.Exit(1)
	}
	pipe := relay.NewCiphertextRelay(32 * 1024)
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
	_ = pipe
	<-ctx.Done()
}
