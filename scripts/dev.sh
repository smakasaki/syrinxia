#!/usr/bin/env bash
# dev.sh — start the Syrinxia stack locally
#
# Usage:
#   ./scripts/dev.sh            # start infra + api + workers (all)
#   ./scripts/dev.sh infra      # start only docker services
#   ./scripts/dev.sh api        # start only the API (assumes infra is up)
#   ./scripts/dev.sh workers    # start only workers (assumes infra is up)
#   ./scripts/dev.sh stop       # stop and remove containers

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"

RED=$'\033[0;31m'
GRN=$'\033[0;32m'
YLW=$'\033[0;33m'
BLU=$'\033[0;34m'
CYN=$'\033[0;36m'
RST=$'\033[0m'

log()  { echo -e "${BLU}[dev]${RST} $*"; }
ok()   { echo -e "${GRN}[dev]${RST} $*"; }
warn() { echo -e "${YLW}[dev]${RST} $*"; }
die()  { echo -e "${RED}[dev]${RST} $*" >&2; exit 1; }

# Cleanup on exit
PIDS=()
cleanup() {
  warn "Shutting down..."
  for pid in "${PIDS[@]+"${PIDS[@]}"}"; do
    kill "$pid" 2>/dev/null || true
  done
  wait 2>/dev/null || true
  ok "All processes stopped."
}
trap cleanup SIGINT SIGTERM EXIT

# Helpers
require() {
  command -v "$1" &>/dev/null || die "'$1' not found. Install it and retry."
}

wait_healthy() {
  local service="$1"
  local max=60
  local i=0
  log "Waiting for $service to become healthy..."
  until docker compose -f "$ROOT/docker-compose.yml" ps "$service" \
        | grep -q "healthy"; do
    sleep 2
    i=$((i + 2))
    [ "$i" -ge "$max" ] && die "$service did not become healthy in ${max}s"
  done
  ok "$service is healthy"
}

# Subcommands
cmd_garage_init() {
  log "Initialising Garage (idempotent)..."
  INIT_OUT=$(sh "$ROOT/infra/garage/init.sh" 2>&1)
  echo "$INIT_OUT" | sed "s/^/  [garage-init] /"

  KEY_ID=$(echo "$INIT_OUT" | grep "Key ID" | awk '{print $NF}')
  SECRET_KEY=$(echo "$INIT_OUT" | grep "Secret key" | awk '{print $NF}')

  if [ -n "$KEY_ID" ] && [ -n "$SECRET_KEY" ]; then
    # Export as .NET config env-var overrides so dotnet run picks them up.
    export S3__AccessKey="$KEY_ID"
    export S3__SecretKey="$SECRET_KEY"
    ok "S3 credentials exported (Key ID: ${KEY_ID})"
  fi

  ok "Garage ready."
}

cmd_stop() {
  log "Stopping docker services..."
  docker compose -f "$ROOT/docker-compose.yml" down
  ok "Infra stopped."
  exit 0
}

cmd_infra() {
  require docker
  log "Starting infra (postgres, rabbitmq, garage)..."
  docker compose -f "$ROOT/docker-compose.yml" up -d --remove-orphans \
    postgres rabbitmq garage
  wait_healthy postgres
  wait_healthy rabbitmq
  wait_healthy garage
  cmd_garage_init
  ok "Infra ready."
}

cmd_api() {
  require dotnet
  log "Starting API..."
  (cd "$ROOT" && ASPNETCORE_ENVIRONMENT=Development \
    dotnet run --project server/src/Syrinxia.Api) \
    2>&1 | sed "s/^/${GRN}[api]${RST} /" &
  PIDS+=($!)
  ok "API started (pid ${PIDS[-1]})"
}

cmd_workers() {
  require dotnet
  log "Starting Workers..."
  (cd "$ROOT" && ASPNETCORE_ENVIRONMENT=Development \
    dotnet run --project server/src/Syrinxia.Workers) \
    2>&1 | sed "s/^/${CYN}[workers]${RST} /" &
  PIDS+=($!)
  ok "Workers started (pid ${PIDS[-1]})"
}

# Main
MODE="${1:-all}"

case "$MODE" in
  stop)
    trap - EXIT
    cmd_stop
    ;;
  infra)
    cmd_infra
    wait
    ;;
  api)
    cmd_api
    wait
    ;;
  workers)
    cmd_workers
    wait
    ;;
  all)
    cmd_infra
    cmd_api
    cmd_workers
    ok "All services running. Press Ctrl-C to stop."
    wait
    ;;
  *)
    echo "Usage: $0 [all|infra|api|workers|stop]"
    echo ""
    echo "  all      infra + api + workers"
    echo "  infra    docker services only (postgres, rabbitmq, garage)"
    echo "  api      API dev server (requires infra)"
    echo "  workers  Worker service (requires infra)"
    echo "  stop     docker compose down"
    exit 1
    ;;
esac
