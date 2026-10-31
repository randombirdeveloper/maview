package httpapi

import (
	"context"
	"crypto/tls"
	"encoding/json"
	"net/http"
	"time"

	"github.com/maview/remotedesk/backend/internal/config"
	"github.com/maview/remotedesk/backend/internal/pairing"
	"github.com/maview/remotedesk/backend/internal/registry"
	"github.com/maview/remotedesk/backend/internal/signaling"
)

type Server struct {
	cfg      config.ServerConfig
	registry *registry.PeerRegistry
	pairing  *pairing.PairingStore
	hub      *signaling.Hub
	httpSrv  *http.Server
}

func NewServer(
	cfg config.ServerConfig,
	reg *registry.PeerRegistry,
	pair *pairing.PairingStore,
	hub *signaling.Hub,
) *Server {
	s := &Server{
		cfg:      cfg,
		registry: reg,
		pairing:  pair,
		hub:      hub,
	}
	mux := http.NewServeMux()
	mux.HandleFunc("GET /healthz", s.handleHealth)
	mux.HandleFunc("POST /v1/peers/register", s.handleRegister)
	mux.HandleFunc("POST /v1/signals/send", s.handleSignalSend)
	s.httpSrv = &http.Server{
		Addr:              cfg.ListenAddr,
		Handler:           mux,
		ReadHeaderTimeout: 5 * time.Second,
		TLSConfig: &tls.Config{
			MinVersion: tls.VersionTLS13,
		},
	}
	return s
}

func (s *Server) Start() error {
	if s.cfg.TLSCertFile != "" && s.cfg.TLSKeyFile != "" {
		return s.httpSrv.ListenAndServeTLS(s.cfg.TLSCertFile, s.cfg.TLSKeyFile)
	}
	return s.httpSrv.ListenAndServe()
}

func (s *Server) Shutdown(ctx context.Context) error {
	return s.httpSrv.Shutdown(ctx)
}

func (s *Server) handleHealth(w http.ResponseWriter, _ *http.Request) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	_ = json.NewEncoder(w).Encode(map[string]string{"status": "ok"})
}

func (s *Server) handleRegister(w http.ResponseWriter, r *http.Request) {
	var req struct {
		PeerID   string `json:"peerId"`
		Endpoint string `json:"endpoint"`
	}
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "invalid json", http.StatusBadRequest)
		return
	}
	if err := s.registry.Register(r.Context(), req.PeerID, req.Endpoint); err != nil {
		http.Error(w, "registration failed", http.StatusUnprocessableEntity)
		return
	}
	w.WriteHeader(http.StatusCreated)
}

func (s *Server) handleSignalSend(w http.ResponseWriter, r *http.Request) {
	var env signaling.Envelope
	if err := json.NewDecoder(r.Body).Decode(&env); err != nil {
		http.Error(w, "invalid json", http.StatusBadRequest)
		return
	}
	if err := s.hub.Route(r.Context(), env); err != nil {
		http.Error(w, "routing failed", http.StatusUnprocessableEntity)
		return
	}
	w.WriteHeader(http.StatusAccepted)
}
