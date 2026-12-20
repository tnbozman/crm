#!/usr/bin/env bash
# make dast (S2A-3): OWASP ZAP against the published host, judged by scripts/checks/zap-results.sh.
#   (default)  Baseline (passive) scan of the anonymous surface: Production settings, no identity provider, dev login
#              off. The PR gate.
#   --full     Active API scan (every OpenAPI operation) as the readonly persona: the same build in a CI-only Development configuration with
#              dev login on, over HTTPS with the development certificate. Weekly.
# Needs PostgreSQL (CRM_DB_*) and Docker. Reports go to artifacts/dast/. Nothing here is a production value.
set -euo pipefail

cd "$(dirname "$0")/.."

MODE=baseline
[[ "${1:-}" == "--full" ]] && MODE=full

# ZAP 2.17.1, the ZAP project's image on Docker Hub, pinned by digest. To bump: docker pull zaproxy/zap-stable,
# then copy the RepoDigest from docker image inspect.
ZAP_IMAGE=zaproxy/zap-stable@sha256:d0fa70b1d435b883ed66ab97f8b50a5406dc75e9fbaeef80a8884293c8f9437c

: "${CRM_DB_HOST:?set by the devcontainer or CI}"
: "${CRM_DB_PASSWORD:?set by the devcontainer or CI}"
command -v docker >/dev/null || { echo "dast: docker is needed to run ZAP" >&2; exit 1; }

OUT=artifacts/dast
rm -rf "$OUT" && mkdir -p "$OUT" && chmod 777 "$OUT" # ZAP runs as uid 1000 in its container
cp .zap/rules.tsv "$OUT/rules.tsv"

DB=crm_dast
export ConnectionStrings__Crm="Host=$CRM_DB_HOST;Database=$DB;Username=${CRM_DB_USER:-postgres};Password=$CRM_DB_PASSWORD"
echo "dast: migrating $DB"
DOTNET_ENVIRONMENT=Development dotnet run --project src/Crm.Migrator -p:SkipFrontend=true -- --reset >/dev/null

if [[ ! -f artifacts/publish/wwwroot/index.html ]]; then
    echo "dast: publishing the host"
    make --no-print-directory publish >/dev/null
fi

PORT=8081
OPENAPI=openapi/Crm.Host.json
if [[ $MODE == baseline ]]; then
    URL="http://127.0.0.1:$PORT"
    HOST_ENV=(ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS="$URL")
else
    URL="https://127.0.0.1:$PORT"
    dotnet dev-certs https >/dev/null
    HOST_ENV=(ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="$URL" Auth__DevLogin__Enabled=true)
fi

if curl -sk -m 2 -o /dev/null "$URL/"; then
    echo "dast: $URL is already in use" >&2
    exit 1
fi

LOG="$OUT/host.log"
# Run from the publish folder so the host finds wwwroot; the appsettings it reads are the published ones.
(cd artifacts/publish && setsid env "${HOST_ENV[@]}" dotnet Crm.Host.dll >"$OLDPWD/$LOG" 2>&1 </dev/null) &
HOST_PID=$!
cleanup() {
    kill -TERM -- "-$HOST_PID" 2>/dev/null || pkill -TERM -f "dotnet Crm.Host.dll" 2>/dev/null || true
    wait "$HOST_PID" 2>/dev/null || true
}
trap cleanup EXIT

for _ in $(seq 1 60); do
    curl -sk -m 2 "$URL/api/v1/health" 2>/dev/null | grep '"status":"ok"' >/dev/null && break
    if ! kill -0 "$HOST_PID" 2>/dev/null; then
        echo "dast: the host exited before it answered. Log:" >&2
        tail -30 "$LOG" >&2
        exit 1
    fi
    sleep 1
done

ZAP_ARGS=(-t "$URL" -c rules.tsv -J zap-report.json -r zap-report.html -w zap-report.md -I)
if [[ $MODE == full ]]; then
    # Sign in as the readonly persona and send its session cookie with every ZAP request.
    curl -sk -c "$OUT/cookies.txt" -o /dev/null -w '%{http_code}' -X POST "$URL/api/v1/access/dev-sign-in/readonly" | grep -qx 204 \
        || { echo "dast: dev sign-in as readonly failed" >&2; exit 1; }
    COOKIE=$(awk '!/^#/ || /^#HttpOnly_/ { if (NF >= 7) printf "%s%s=%s", (n++ ? "; " : ""), $6, $7 }' "$OUT/cookies.txt")
    rm -f "$OUT/cookies.txt"
    ZAP_ARGS+=(-z "-config replacer.full_list(0).description=session -config replacer.full_list(0).enabled=true
        -config replacer.full_list(0).matchtype=REQ_HEADER -config replacer.full_list(0).matchstr=Cookie
        -config replacer.full_list(0).regex=false -config replacer.full_list(0).replacement=$COOKIE")
    # The API scan actively attacks every operation in the OpenAPI document; the SPA shell is covered by the baseline.
    cp "$OPENAPI" "$OUT/openapi.json"
    ZAP_ARGS=(-t openapi.json -f openapi -O "$URL" "${ZAP_ARGS[@]:2}")
    SCAN=zap-api-scan.py
else
    SCAN=zap-baseline.py
fi

echo "dast: ZAP $SCAN against $URL"
docker run --rm --network host -v "$PWD/$OUT:/zap/wrk:rw" "$ZAP_IMAGE" "$SCAN" "${ZAP_ARGS[@]}" >"$OUT/zap.log" 2>&1 || {
    code=$?
    # -I makes ZAP exit 0 on warnings and failures; anything else is a scan error (3) or a crash.
    echo "dast: ZAP exited with $code. Log tail:" >&2
    tail -30 "$OUT/zap.log" >&2
    exit 1
}

bash scripts/checks/zap-results.sh "$OUT/zap-report.json" .zap/rules.tsv
