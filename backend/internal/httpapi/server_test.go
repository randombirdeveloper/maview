package httpapi_test

import (
	"context"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"golang.org/x/net/websocket"

	"github.com/maview/remotedesk/backend/internal/config"
	"github.com/maview/remotedesk/backend/internal/httpapi"
	"github.com/maview/remotedesk/backend/internal/pairing"
	"github.com/maview/remotedesk/backend/internal/registry"
	"github.com/maview/remotedesk/backend/internal/signaling"
)

func createTestServer() (*httptest.Server, *signaling.Hub) {
	cfg := config.ServerConfig{
		ListenAddr:      ":0",
		MaxRequestsMin:  60,
		ShutdownTimeout: time.Second,
	}
	hub := signaling.NewHub(16)
	srv := httpapi.NewServer(cfg, httpapi.ServerServices{
		Registry: registry.NewPeerRegistry(),
		Pairing:  pairing.NewPairingStore(3),
		Hub:      hub,
	})
	ts := httptest.NewServer(srv.Handler())
	return ts, hub
}

func TestServer_HealthCheck(t *testing.T) {
	ts, _ := createTestServer()
	defer ts.Close()
	resp, err := http.Get(ts.URL + "/healthz")
	if err != nil {
		t.Fatalf("healthcheck request failed: %v", err)
	}
	defer func() {
		_ = resp.Body.Close()
	}()
	if resp.StatusCode != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", resp.StatusCode)
	}
}

func TestServer_PeerRegisterAndResolve(t *testing.T) {
	ts, _ := createTestServer()
	defer ts.Close()
	body := `{"peerId":"p-1","endpoint":"10.0.0.1:49180"}`
	resp, err := http.Post(ts.URL+"/v1/peers/register", "application/json", strings.NewReader(body))
	if err != nil || resp.StatusCode != http.StatusCreated {
		t.Fatalf("register failed, status=%d, err=%v", resp.StatusCode, err)
	}
	_ = resp.Body.Close()
	resResp, err := http.Get(ts.URL + "/v1/peers/resolve?peerId=p-1")
	if err != nil || resResp.StatusCode != http.StatusOK {
		t.Fatalf("resolve failed, status=%d, err=%v", resResp.StatusCode, err)
	}
	defer func() {
		_ = resResp.Body.Close()
	}()
}

func TestServer_PairingIssueAndRedeem(t *testing.T) {
	ts, _ := createTestServer()
	defer ts.Close()
	issueBody := `{"peerId":"p-pair","code":"123-456-789"}`
	resp, err := http.Post(ts.URL+"/v1/pairing/issue", "application/json", strings.NewReader(issueBody))
	if err != nil || resp.StatusCode != http.StatusCreated {
		t.Fatalf("issue failed: status=%d, err=%v", resp.StatusCode, err)
	}
	_ = resp.Body.Close()
	redeemBody := `{"peerId":"p-pair","code":"123-456-789"}`
	redResp, err := http.Post(ts.URL+"/v1/pairing/redeem", "application/json", strings.NewReader(redeemBody))
	if err != nil || redResp.StatusCode != http.StatusOK {
		t.Fatalf("redeem failed: status=%d, err=%v", redResp.StatusCode, err)
	}
	_ = redResp.Body.Close()
}

func TestServer_WebSocketSignaling(t *testing.T) {
	ts, hub := createTestServer()
	defer ts.Close()
	wsURL := "ws" + strings.TrimPrefix(ts.URL, "http") + "/v1/signals/ws?peerId=ws-peer"
	ws, err := websocket.Dial(wsURL, "", ts.URL)
	if err != nil {
		t.Fatalf("websocket dial failed: %v", err)
	}
	defer func() {
		_ = ws.Close()
	}()
	outEnv := signaling.Envelope{Kind: "OFFER", SourcePeer: "ws-peer", TargetPeer: "target-peer", Payload: "hello"}
	if err := websocket.JSON.Send(ws, outEnv); err != nil {
		t.Fatalf("websocket send failed: %v", err)
	}
	dequeued, err := hub.Dequeue(context.Background(), "target-peer")
	if err != nil || dequeued.Payload != "hello" {
		t.Fatalf("hub dequeue failed: %v, env=%+v", err, dequeued)
	}
	inEnv := signaling.Envelope{Kind: "ANSWER", SourcePeer: "target-peer", TargetPeer: "ws-peer", Payload: "world"}
	_ = hub.Route(context.Background(), inEnv)
	var received signaling.Envelope
	if err := websocket.JSON.Receive(ws, &received); err != nil || received.Payload != "world" {
		t.Fatalf("websocket receive failed: %v, received=%+v", err, received)
	}
}
