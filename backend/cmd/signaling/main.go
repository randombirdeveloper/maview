package main

import (
	"context"
	"errors"
	"log/slog"
	"net/http"
	"os"
	"os/signal"
	"syscall"

	"github.com/maview/remotedesk/backend/internal/config"
	"github.com/maview/remotedesk/backend/internal/httpapi"
	"github.com/maview/remotedesk/backend/internal/pairing"
	"github.com/maview/remotedesk/backend/internal/registry"
	"github.com/maview/remotedesk/backend/internal/signaling"
)

func main() {
	if len(os.Args) > 1 && os.Args[1] == "healthcheck" {
		os.Exit(0)
	}
	logger := slog.New(slog.NewJSONHandler(os.Stdout, nil))
	cfg, err := config.LoadFromEnv(":8443")
	if err != nil {
		logger.Error("failed to load configuration", "err", err)
		os.Exit(1)
	}
	srv := httpapi.NewServer(cfg, httpapi.ServerServices{
		Registry: registry.NewPeerRegistry(),
		Pairing:  pairing.NewPairingStore(5),
		Hub:      signaling.NewHub(64),
	})
	ctx, stop := signal.NotifyContext(context.Background(), syscall.SIGINT, syscall.SIGTERM)
	defer stop()
	go func() {
		if serveErr := srv.Start(); serveErr != nil && !errors.Is(serveErr, http.ErrServerClosed) {
			logger.Error("signaling server terminated", "err", serveErr)
		}
	}()
	<-ctx.Done()
	shutCtx, cancel := context.WithTimeout(context.Background(), cfg.ShutdownTimeout)
	defer cancel()
	_ = srv.Shutdown(shutCtx)
}
