#!/usr/bin/env bash
# Checks the devcontainer environment. Exit non-zero if any check fails.
# Run via: make doctor
set -euo pipefail

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }
pass() { echo "ok:   $*"; }

# ---------------------------------------------------------------------------
# Tool checks
# ---------------------------------------------------------------------------

# dotnet must be 10.x
if ! command -v dotnet &>/dev/null; then
    fail "dotnet not found"
else
    DOTNET_VER=$(dotnet --version 2>/dev/null)
    if [[ "$DOTNET_VER" != 10.* ]]; then
        fail "dotnet version is $DOTNET_VER, need 10.x"
    else
        pass "dotnet $DOTNET_VER"
    fi
fi

for tool in node pnpm make psql curl openssl git; do
    if ! command -v "$tool" &>/dev/null; then
        fail "$tool not found"
    else
        pass "$tool present"
    fi
done

# ASP.NET Core HTTPS development certificate (make run serves https://localhost:5001)
if dotnet dev-certs https --check &>/dev/null; then
    pass "HTTPS development certificate present"
else
    fail "no HTTPS development certificate (post-create runs: dotnet dev-certs https)"
fi

# ---------------------------------------------------------------------------
# PostgreSQL connectivity
# ---------------------------------------------------------------------------

DB_HOST="${CRM_DB_HOST:-}"
DB_USER="${CRM_DB_USER:-postgres}"
if [[ -z "$DB_HOST" ]]; then
    fail "CRM_DB_HOST not set"
elif [[ -z "${CRM_DB_PASSWORD:-}" ]]; then
    fail "CRM_DB_PASSWORD not set (the devcontainer sets it from docker-compose.yml; rebuild the container)"
elif PGPASSWORD="$CRM_DB_PASSWORD" psql -h "$DB_HOST" -U "$DB_USER" -d postgres -tAc 'SELECT 1' &>/dev/null; then
    pass "PostgreSQL at $DB_HOST accepts login"
else
    fail "PostgreSQL at $DB_HOST did not accept login ($DB_USER / \$CRM_DB_PASSWORD)"
fi

# ---------------------------------------------------------------------------
# Keycloak (development IdP, S1-6a)
# ---------------------------------------------------------------------------

if [[ -z "${CRM_KEYCLOAK_URL:-}" ]]; then
    fail "CRM_KEYCLOAK_URL not set (the devcontainer sets it; rebuild the container)"
elif ! curl -fsS "$CRM_KEYCLOAK_URL/realms/crm/.well-known/openid-configuration" >/dev/null 2>&1; then
    fail "Keycloak discovery document not reachable at $CRM_KEYCLOAK_URL/realms/crm (is the keycloak service healthy?)"
elif bash scripts/checks/keycloak-signin.sh >/dev/null 2>&1; then
    pass "Keycloak crm realm reachable; every persona signs in with code + PKCE"
else
    fail "Keycloak persona sign-in failed: run bash scripts/checks/keycloak-signin.sh for details"
fi

# ---------------------------------------------------------------------------
# VS Code extensions parity
# ---------------------------------------------------------------------------

DC_JSON=".devcontainer/devcontainer.json"
VS_JSON=".vscode/extensions.json"

if [[ ! -f "$DC_JSON" ]]; then
    fail "$DC_JSON not found"
elif [[ ! -f "$VS_JSON" ]]; then
    fail "$VS_JSON not found"
else
    DC_EXTS=$(jq -r '.customizations.vscode.extensions[] | ascii_downcase' "$DC_JSON" | sort)
    VS_EXTS=$(jq -r '.recommendations[] | ascii_downcase' "$VS_JSON" | sort)
    if [[ "$DC_EXTS" == "$VS_EXTS" ]]; then
        pass "VS Code extensions match devcontainer"
    else
        fail "VS Code extensions mismatch between $DC_JSON and $VS_JSON"
        diff <(echo "$DC_EXTS") <(echo "$VS_EXTS") >&2 || true
    fi
fi

# ---------------------------------------------------------------------------
# Summary
# ---------------------------------------------------------------------------

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "doctor: all checks passed."
else
    echo "doctor: $ERRORS check(s) failed." >&2
    exit 1
fi
