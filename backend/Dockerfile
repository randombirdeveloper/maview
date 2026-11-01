FROM golang:1.26 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /out/signaling ./cmd/signaling
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /out/relay ./cmd/relay

FROM gcr.io/distroless/static-debian12:nonroot
COPY --from=build /out/signaling /signaling
COPY --from=build /out/relay /relay
USER nonroot:nonroot
EXPOSE 8443 8444
HEALTHCHECK --interval=10s --timeout=3s --retries=3 CMD ["/signaling", "healthcheck"]
ENTRYPOINT ["/signaling"]
