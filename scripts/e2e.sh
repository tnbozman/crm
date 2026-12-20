#!/usr/bin/env bash
# make test-e2e (S1-9c): migrate a throwaway database, start the built host on https://localhost:5001 as in Development,
# and run the Playwright journeys against it and Keycloak. Needs PostgreSQL (CRM_DB_*), Keycloak (CRM_KEYCLOAK_URL) and
# port 5001 free. Development settings only; nothing here is a production value.
set -euo pipefail

cd "$(dirname "$0")/.."

: "${CRM_DB_HOST:?set by the devcontainer or CI}"
: "${CRM_DB_PASSWORD:?set by the devcontainer or CI}"
: "${CRM_KEYCLOAK_URL:?set by the devcontainer or CI, for example http://localhost:8080}"

if curl -sk -m 2 -o /dev/null https://127.0.0.1:5001/; then
    echo "FAIL: https://localhost:5001 is already in use; stop make dev, make run or the debugger first." >&2
    exit 1
fi

DB=crm_e2e
export ConnectionStrings__Crm="Host=$CRM_DB_HOST;Database=$DB;Username=${CRM_DB_USER:-postgres};Password=$CRM_DB_PASSWORD"

echo "e2e: migrating $DB"
DOTNET_ENVIRONMENT=Development dotnet run --project src/Crm.Migrator -p:SkipFrontend=true -- --reset

echo "e2e: building the host and the SPA it serves"
dotnet build src/Crm.Host -c Debug -v q -nologo

# Kestrel serves https with the ASP.NET Core development certificate; create it if this machine has none (not trusted).
dotnet dev-certs https >/dev/null

LOG=$(mktemp)
# The browser reaches Keycloak at CRM_KEYCLOAK_URL, and so does the host here (no devcontainer keycloak host name).
setsid env Auth__IdentityProviders__0__MetadataAddress="$CRM_KEYCLOAK_URL/realms/crm/.well-known/openid-configuration" \
    dotnet run --project src/Crm.Host --no-build --launch-profile https >"$LOG" 2>&1 </dev/null &
HOST_PID=$!
cleanup() {
    kill -TERM -- "-$HOST_PID" 2>/dev/null || true
    for _ in $(seq 1 10); do pgrep -g "$HOST_PID" >/dev/null || break; sleep 1; done
    kill -KILL -- "-$HOST_PID" 2>/dev/null || true
    wait "$HOST_PID" 2>/dev/null || true
    rm -f "$LOG"
}
trap cleanup EXIT

for _ in $(seq 1 90); do
    if curl -sk -m 2 https://127.0.0.1:5001/api/v1/health 2>/dev/null | grep '"status":"ok"' >/dev/null; then
        break
    fi
    if ! kill -0 "$HOST_PID" 2>/dev/null; then
        echo "FAIL: the host exited before it answered. Log:" >&2
        tail -30 "$LOG" >&2
        exit 1
    fi
    sleep 1
done

cd src/web
pnpm exec playwright test "$@"
