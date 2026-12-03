#!/usr/bin/env bash
# S1-6a: checks the Keycloak devcontainer service and the crm realm as code. Run via: make lint
# The repository is public, so the realm may hold only synthetic personas and the published development-only values.
set -euo pipefail

cd "$(dirname "$0")/../.."

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

COMPOSE=.devcontainer/docker-compose.yml
DEVCONTAINER=.devcontainer/devcontainer.json
REALM=.devcontainer/keycloak/crm-realm.json
ROLES=src/Crm.SharedKernel/Security/Roles.cs

# The only secret-like values the realm may contain: published on purpose, development only (CLAUDE.md security rules).
DEV_CLIENT_SECRET="crm-web-dev-secret-not-for-production"
DEV_PERSONA_PASSWORD="Dev_Only_Persona_Passw0rd!"
PERSONAS="admin auditor delivery finance readonly sales"

# The keycloak service block of the compose file: from "  keycloak:" to the next service or top-level key.
service_block() { awk '/^  keycloak:/{on=1; print; next} on && /^  [a-z]|^[a-z]/{exit} on{print}' "$COMPOSE"; }
KC=$(service_block)

# A. The service exists, pinned to an exact version, with no published ports, a health check and the realm import.
if [[ -z "$KC" ]]; then
    fail "$COMPOSE has no keycloak service"
else
    grep -qE '^    image: quay\.io/keycloak/keycloak:[0-9]+\.[0-9]+\.[0-9]+$' <<<"$KC" \
        || fail "keycloak image must be quay.io/keycloak/keycloak pinned to an exact x.y.z version"
    ! grep -qE '^    ports:' <<<"$KC" || fail "keycloak publishes ports on the host; use VS Code forwarding (\"keycloak:8080\")"
    grep -qE '^    healthcheck:' <<<"$KC" || fail "keycloak has no health check"
    grep -q -- '--import-realm' <<<"$KC" || fail "keycloak does not start with --import-realm"
    grep -qE '/opt/keycloak/data/import' <<<"$KC" || fail "keycloak does not mount the realm folder at /opt/keycloak/data/import"
fi

# B. VS Code forwards Keycloak from the keycloak service (localhost-only on the developer's machine).
jq -e '.forwardPorts // [] | index("keycloak:8080")' "$DEVCONTAINER" >/dev/null \
    || fail "$DEVCONTAINER does not forward \"keycloak:8080\""
if jq -e '.forwardPorts // [] | map(tostring) | index("8080")' "$DEVCONTAINER" >/dev/null; then
    fail "$DEVCONTAINER forwards 8080 from the app container, where nothing listens; use \"keycloak:8080\""
fi

# C. The realm file.
if ! jq empty "$REALM" 2>/dev/null; then
    fail "$REALM is missing or not valid JSON"
else
    [[ "$(jq -r '.realm' "$REALM")" == crm ]] || fail "$REALM is not the crm realm"

    CLIENT=$(jq -c '.clients[]? | select(.clientId == "crm-web")' "$REALM")
    if [[ -z "$CLIENT" ]]; then
        fail "$REALM has no crm-web client"
    else
        jq -e '.protocol == "openid-connect"' <<<"$CLIENT" >/dev/null || fail "crm-web is not an OIDC client"
        jq -e '.publicClient == false and .clientAuthenticatorType == "client-secret"' <<<"$CLIENT" >/dev/null \
            || fail "crm-web must be confidential (client secret)"
        jq -e '.standardFlowEnabled == true and .implicitFlowEnabled == false and .directAccessGrantsEnabled == false
               and (.serviceAccountsEnabled // false) == false
               and ((.attributes["oauth2.device.authorization.grant.enabled"] // "false") == "false")' <<<"$CLIENT" >/dev/null \
            || fail "crm-web must allow the authorization code flow only (no implicit, password, device or client-credentials grants)"
        jq -e '.attributes["pkce.code.challenge.method"] == "S256"' <<<"$CLIENT" >/dev/null || fail "crm-web must require PKCE (S256)"
        jq -e '(.redirectUris | length) > 0 and all(.redirectUris[]; test("\\*") | not)' <<<"$CLIENT" >/dev/null \
            || fail "crm-web redirect URIs must be exact (no wildcards)"
        jq -e '(.webOrigins // []) | all(.[]; . != "*" and . != "+")' <<<"$CLIENT" >/dev/null \
            || fail "crm-web web origins must be exact"
        [[ "$(jq -r '.secret' <<<"$CLIENT")" == "$DEV_CLIENT_SECRET" ]] \
            || fail "crm-web secret must be the published development-only value"
    fi

    # Realm roles match Crm.SharedKernel.Security.Roles (the claim values the CRM maps).
    expected_roles=$(grep -oE 'public const string [A-Za-z]+ = nameof\([A-Za-z]+\);' "$ROLES" | sed -E 's/.*nameof\(([A-Za-z]+)\).*/\1/' | sort | xargs)
    realm_roles=$(jq -r '.roles.realm[]?.name' "$REALM" | grep -vE '^(offline_access|uma_authorization|default-roles-crm)$' | sort | xargs)
    [[ -n "$expected_roles" && "$realm_roles" == "$expected_roles" ]] \
        || fail "realm roles [$realm_roles] do not match Roles.cs [$expected_roles]"

    # One synthetic user per persona, holding the matching role.
    users=$(jq -r '.users[]?.username' "$REALM" | sort | xargs)
    [[ "$users" == "$PERSONAS" ]] || fail "realm users [$users] are not exactly the personas [$PERSONAS]"
    while IFS=$'\t' read -r user roles; do
        persona_role=$(grep -oE "nameof\([A-Za-z]+\)" "$ROLES" | sed -E 's/nameof\((.*)\)/\1/' | awk -v u="$user" 'tolower($0) == u')
        grep -qw "$persona_role" <<<"$roles" || fail "user $user does not hold realm role $persona_role"
    done < <(jq -r '.users[]? | [.username, ((.realmRoles // []) | join(" "))] | @tsv' "$REALM")

    # D. Nothing real or secret: emails on the reserved .example domain, only the published development values.
    jq -r '.. | objects | .email? // empty' "$REALM" | while IFS= read -r email; do
        [[ "$email" == *@crm.example ]] || fail "email $email is not on the reserved crm.example domain"
    done
    jq -r '.users[]?.credentials[]? | [.type, .value // ""] | @tsv' "$REALM" | while IFS=$'\t' read -r type value; do
        [[ "$type" == password && "$value" == "$DEV_PERSONA_PASSWORD" ]] \
            || fail "a user credential is not the published development persona password"
    done
    jq -e '[.. | objects | .secret? // empty] | all(. == "'"$DEV_CLIENT_SECRET"'")' "$REALM" >/dev/null \
        || fail "$REALM contains a client secret other than the published development value"
    ! jq -e '[.. | objects | select(has("privateKey"))] | length > 0' "$REALM" >/dev/null \
        || fail "$REALM contains private keys; let Keycloak generate realm keys at import"
fi

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "keycloak-config: all checks passed."
else
    echo "keycloak-config: $ERRORS check(s) failed." >&2
    exit 1
fi
