#!/usr/bin/env bash
# S1-6a: proves every persona can sign in to the crm realm through crm-web with the authorization code flow and PKCE,
# and that the access token carries the issuer the browser sees and the persona's role. Run via: make doctor
# Front channel (browser): http://localhost:8080. Back channel (app container): $CRM_KEYCLOAK_URL (http://keycloak:8080).
set -euo pipefail

cd "$(dirname "$0")/../.."

BACK="${CRM_KEYCLOAK_URL:?CRM_KEYCLOAK_URL is not set (the devcontainer sets it)}"
FRONT="http://localhost:8080"
REALM_URL="$FRONT/realms/crm"
CLIENT_ID=crm-web
CLIENT_SECRET=crm-web-dev-secret-not-for-production   # published, development only
PASSWORD='Dev_Only_Persona_Passw0rd!'                # published, development only
REDIRECT_URI=https://localhost:5001/signin-oidc/keycloak-oidc
# The browser's localhost:8080 is the keycloak service seen from here.
BACK_HOSTPORT="${BACK#http://}"
CONNECT=(--connect-to "localhost:8080:${BACK_HOSTPORT}")

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

b64url() { openssl base64 -A | tr '+/' '-_' | tr -d '='; }
jwt_payload() {
    local part
    part=$(cut -d. -f2 <<<"$1" | tr '_-' '/+')
    while (( ${#part} % 4 )); do part+="="; done
    base64 -d <<<"$part"
}

discovery=$(curl -fsS "$BACK/realms/crm/.well-known/openid-configuration") || { echo "FAIL: discovery document not reachable at $BACK" >&2; exit 1; }
[[ "$(jq -r .issuer <<<"$discovery")" == "$REALM_URL" ]] || fail "issuer is $(jq -r .issuer <<<"$discovery"), expected $REALM_URL"
TOKEN_ENDPOINT=$(jq -r .token_endpoint <<<"$discovery")
[[ "$TOKEN_ENDPOINT" == "$BACK/"* ]] || fail "token endpoint $TOKEN_ENDPOINT is not on the back channel $BACK"

for persona in admin auditor delivery finance readonly sales; do
    jar=$(mktemp)
    verifier=$(openssl rand 32 | b64url)
    challenge=$(printf '%s' "$verifier" | openssl dgst -sha256 -binary | b64url)
    state=$(openssl rand -hex 8)

    login_page=$(curl -fsS "${CONNECT[@]}" -c "$jar" -b "$jar" -G "$REALM_URL/protocol/openid-connect/auth" \
        --data-urlencode "client_id=$CLIENT_ID" --data-urlencode "redirect_uri=$REDIRECT_URI" \
        --data-urlencode "response_type=code" --data-urlencode "scope=openid" --data-urlencode "state=$state" \
        --data-urlencode "code_challenge=$challenge" --data-urlencode "code_challenge_method=S256")
    action=$(grep -oE 'action="[^"]+"' <<<"$login_page" | head -1 | sed -E 's/action="([^"]+)"/\1/; s/&amp;/\&/g')
    if [[ -z "$action" ]]; then
        fail "$persona: no login form"
        rm -f "$jar"; continue
    fi

    location=$(curl -sS "${CONNECT[@]}" -c "$jar" -b "$jar" -o /dev/null -w '%{redirect_url}' "$action" \
        --data-urlencode "username=$persona" --data-urlencode "password=$PASSWORD")
    rm -f "$jar"
    code=$(sed -nE 's/.*[?&]code=([^&]+).*/\1/p' <<<"$location")
    if [[ "$location" != "$REDIRECT_URI"* || -z "$code" ]]; then
        fail "$persona: sign-in did not redirect to $REDIRECT_URI with a code"
        continue
    fi
    [[ "$location" == *"state=$state"* ]] || fail "$persona: state not returned"

    tokens=$(curl -fsS "$TOKEN_ENDPOINT" -u "$CLIENT_ID:$CLIENT_SECRET" \
        --data-urlencode grant_type=authorization_code --data-urlencode "code=$code" \
        --data-urlencode "redirect_uri=$REDIRECT_URI" --data-urlencode "code_verifier=$verifier") \
        || { fail "$persona: token request refused"; continue; }
    claims=$(jwt_payload "$(jq -r .access_token <<<"$tokens")")
    [[ "$(jq -r .iss <<<"$claims")" == "$REALM_URL" ]] || fail "$persona: token issuer is $(jq -r .iss <<<"$claims")"
    roles=$(jq -r '(.roles // []) | join(" ")' <<<"$claims")
    grep -qiw "$persona" <<<"$roles" || fail "$persona: token roles [$roles] do not include the persona's role"
    echo "ok: $persona signed in (roles: $roles)"
done

# A wrong password and a missing PKCE verifier are refused.
jar=$(mktemp)
verifier=$(openssl rand 32 | b64url)
challenge=$(printf '%s' "$verifier" | openssl dgst -sha256 -binary | b64url)
page=$(curl -fsS "${CONNECT[@]}" -c "$jar" -b "$jar" -G "$REALM_URL/protocol/openid-connect/auth" \
    --data-urlencode "client_id=$CLIENT_ID" --data-urlencode "redirect_uri=$REDIRECT_URI" --data-urlencode "response_type=code" \
    --data-urlencode "scope=openid" --data-urlencode "code_challenge=$challenge" --data-urlencode "code_challenge_method=S256")
action=$(grep -oE 'action="[^"]+"' <<<"$page" | head -1 | sed -E 's/action="([^"]+)"/\1/; s/&amp;/\&/g')
location=$(curl -sS "${CONNECT[@]}" -c "$jar" -b "$jar" -o /dev/null -w '%{redirect_url}' "$action" \
    --data-urlencode "username=sales" --data-urlencode "password=wrong-password")
[[ "$location" != *"code="* ]] || fail "a wrong password produced an authorization code"
rm -f "$jar"
no_pkce=$(curl -sS "${CONNECT[@]}" -o /dev/null -w '%{redirect_url} %{http_code}' -G "$REALM_URL/protocol/openid-connect/auth" \
    --data-urlencode "client_id=$CLIENT_ID" --data-urlencode "redirect_uri=$REDIRECT_URI" \
    --data-urlencode "response_type=code" --data-urlencode "scope=openid")
[[ "$no_pkce" == *"error="* ]] || fail "an authorization request without PKCE was not refused ($no_pkce)"

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "keycloak-signin: all personas signed in; wrong password and missing PKCE refused."
else
    echo "keycloak-signin: $ERRORS check(s) failed." >&2
    exit 1
fi
