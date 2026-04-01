#!/usr/bin/env bash
# test.sh — run tests for Syrinxia
#
# Usage:
#   ./scripts/test.sh              # run all tests
#   ./scripts/test.sh unit         # unit tests only (Syrinxia.Workers.Tests)
#   ./scripts/test.sh integration  # integration/E2E tests only (Syrinxia.Api.Tests)

set -uo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"

RED='\033[0;31m'
GRN='\033[0;32m'
YLW='\033[0;33m'
BLU='\033[0;34m'
RST='\033[0m'

log()  { echo -e "${BLU}[test]${RST} $*"; }
ok()   { echo -e "${GRN}[test]${RST} $*"; }
warn() { echo -e "${YLW}[test]${RST} $*"; }
fail() { echo -e "${RED}[test]${RST} $*"; }

PASS=0
FAIL=0
ERRORS=()

record() {
  local label="$1" status="$2"
  if [ "$status" -eq 0 ]; then
    ok "PASS  $label"
    PASS=$((PASS + 1))
  else
    fail "FAIL  $label"
    FAIL=$((FAIL + 1))
    ERRORS+=("$label")
  fi
}

run_capture() {
  local label="$1"; shift
  local rc=0
  "$@" || rc=$?
  record "$label" "$rc"
}

run_unit_tests() {
  log "Running unit tests (Syrinxia.Workers.Tests)..."
  run_capture "unit (Syrinxia.Workers.Tests)" \
    dotnet test "$ROOT/server/tests/Syrinxia.Workers.Tests" \
      --logger "console;verbosity=normal"
}

run_integration_tests() {
  log "Running integration/E2E tests (Syrinxia.Api.Tests)..."
  run_capture "integration (Syrinxia.Api.Tests)" \
    dotnet test "$ROOT/server/tests/Syrinxia.Api.Tests" \
      --logger "console;verbosity=normal"
}

print_summary() {
  echo ""
  echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
  ok "PASSED: $PASS suite(s)"
  if [ "${#ERRORS[@]}" -gt 0 ]; then
    fail "FAILED: $FAIL suite(s)"
    for e in "${ERRORS[@]}"; do
      fail "  ✗ $e"
    done
  fi
  echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
  [ "$FAIL" -eq 0 ]
}

# Entrypoint
MODE="${1:-all}"

case "$MODE" in
  all)
    run_unit_tests
    run_integration_tests
    ;;
  unit)
    run_unit_tests
    ;;
  integration)
    run_integration_tests
    ;;
  *)
    echo "Usage: $0 [all|unit|integration]"
    echo ""
    echo "  all          unit + integration tests"
    echo "  unit         unit tests (Syrinxia.Workers.Tests)"
    echo "  integration  integration/E2E tests (Syrinxia.Api.Tests)"
    exit 1
    ;;
esac

print_summary
