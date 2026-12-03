#!/usr/bin/env bash
# make keycloak-export: saves changes made in the Keycloak admin console back to .devcontainer/keycloak/crm-realm.json.
# Keeps the file curated: realm settings the file already names, realm roles, the crm-* clients and the existing personas
# (Keycloak's partial export leaves out users and masks secrets, so those come from the file). Review the diff.
set -euo pipefail

cd "$(dirname "$0")/.."

KC="${CRM_KEYCLOAK_URL:?CRM_KEYCLOAK_URL is not set (the devcontainer sets it)}"
ADMIN_PASSWORD="${CRM_KEYCLOAK_ADMIN_PASSWORD:?CRM_KEYCLOAK_ADMIN_PASSWORD is not set (the devcontainer sets it)}"
REALM_FILE=.devcontainer/keycloak/crm-realm.json
DEV_CLIENT_SECRET=crm-web-dev-secret-not-for-production

token=$(curl -fsS "$KC/realms/master/protocol/openid-connect/token" \
    --data-urlencode grant_type=password --data-urlencode client_id=admin-cli \
    --data-urlencode username=admin --data-urlencode "password=$ADMIN_PASSWORD" | jq -r .access_token)

exported=$(curl -fsS -X POST -H "Authorization: Bearer $token" \
    "$KC/admin/realms/crm/partial-export?exportClients=true&exportGroupsAndRoles=true")

tmp=$(mktemp)
jq --argjson current "$(cat "$REALM_FILE")" --arg secret "$DEV_CLIENT_SECRET" '
    def strip: walk(if type == "object" then del(.id, .containerId, .clientRole, .composite) else . end);
    . as $e
    | ($current | keys_unsorted - ["roles", "clients", "users"]) as $settings
    | reduce $settings[] as $k ({}; . + {($k): ($e[$k] // $current[$k])})
    | .roles = {realm: [$e.roles.realm[] | select(.name | test("^(offline_access|uma_authorization|default-roles-crm)$") | not)
                         | {name, description}] | sort_by(.name)}
    | .clients = [$e.clients[] | select(.clientId | startswith("crm-"))
                   | if .secret then .secret = $secret else . end | strip]
    | .users = $current.users
' <<<"$exported" >"$tmp"
chmod 644 "$tmp"  # mktemp creates 0600; Keycloak reads the file as a non-root user
mv "$tmp" "$REALM_FILE"

bash scripts/checks/keycloak-config.sh
git --no-pager diff --stat -- "$REALM_FILE" || true
