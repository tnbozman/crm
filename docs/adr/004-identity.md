# ADR-004: Identity is standards-based and IdP-agnostic

- Status: Accepted (revision 2, December 2026; OIDC built in S1-6b). S2B adds SAML and SCIM.
- Supersedes: the earlier default "ASP.NET Core Identity, external login only, Entra ID only".

## Context

The repository is open source and other organisations may run the CRM with their own IdP. Compliance still requires no local passwords and MFA for every user. Entra ID remains our production IdP.

## Decision

- **Production: Entra ID is the only IdP.** It provides SSO over OIDC and is the SCIM source for users and groups (enterprise-app provisioning). Keycloak is for the devcontainer and CI only; startup validation rejects any non-Entra IdP outside Development unless a later ADR approves one.
- ASP.NET Core Identity in external-login-only mode. No password, reset or registration endpoints; `PasswordHash` always null.
- Sign-in by OpenID Connect (authorization code + PKCE) or SAML 2.0 (SP-initiated), using the framework's generic handlers and the library chosen in ADR-017. No vendor identity SDK in the sign-in path.
- External login key: issuer + subject (OIDC) or issuer + persistent NameID (SAML). Never email. Logins are linked by admin action or SCIM `externalId`.
- Provisioning by SCIM 2.0; the CRM is the service provider at `/scim/v2`. In production, manual user creation is off.
- Services authenticate with OAuth 2.0 client credentials (JWT bearer) from allow-listed issuers.
- Per-IdP differences live in `IExternalClaimsMapper` implementations (Keycloak, Entra), selected by DI.
- MFA is enforced by the IdP (Entra Conditional Access, phishing-resistant strength). The CRM can additionally require `amr`/`acr` values.
- Keycloak runs in the devcontainer as the reference IdP for OIDC, SAML and service accounts.

## Identity features intentionally unused

Passwords, lockout counters for passwords, two-factor in the CRM, email confirmation, the Identity API endpoints, registration UI.

## As built (S1-6b)

- The Access module (`src/Modules/Crm.Access/Security`) registers one generic OpenID Connect scheme per `Auth:IdentityProviders` entry, named after the entry, plus the CRM session cookie `crm-session` (cookie `__Host-crm-session`: HttpOnly, Secure, SameSite=Strict since S1-8). The session ends after `Auth:Session:IdleTimeout` without a request (default 15 minutes, between 1 minute and 8 hours, S1-9b); every authenticated request renews it. The API never redirects: anonymous calls get 401 and forbidden ones 403.
- OIDC settings: code flow, query response mode, PKCE, nonce required, issuer = the configured authority, audience = the client ID, no saved tokens, `MapInboundClaims` off, scopes `openid profile email`, per-provider callback `/signin-oidc/{name}`. HTTPS metadata outside Development. Pushed authorization requests are used when the IdP advertises them (Keycloak does).
- `AuthOptionsValidator` (with `ValidateOnStart`) fails startup on a missing or non-URL authority, missing client ID or secret, an unknown claims mapper or protocol, duplicate names, plain HTTP outside Development, or the Keycloak mapper outside Development.
- On a validated ID token, `OidcSignInEvents` calls the external sign-in service (issuer + `sub`, never email) and replaces the token principal with the CRM's: user ID, display name, mapped roles, provider and security stamp. Token claims, tokens and email addresses never reach the cookie. Rejections and protocol failures redirect to `/?signInError=<code>` and log `crm.access.sign_in_failed` without the token's details.
- Endpoints: `GET /api/v1/access/sign-in/{provider}?returnUrl=` (policy `Access:SignIn`, anonymous; local return URLs only), `POST /api/v1/access/sign-out` and `GET /api/v1/access/me` (policy `SignedIn`). No password, registration or Identity API routes exist (tested).
- Sign-out ends the CRM session. When the session came from an OIDC provider with an end-session endpoint, `POST /api/v1/access/sign-out` also returns that provider's end-session URL (client ID, `post_logout_redirect_uri` to the handler's signed-out callback, and state), and the SPA navigates there (RP-initiated logout, S1-9c). The CRM keeps no ID token, so there is no `id_token_hint`, and Keycloak asks the user to confirm. An idle timeout (S1-9b) ends only the CRM session. Admins list, disable and enable users at `/api/v1/access/users` (policy Admin, S1-10). A change sends back the version the admin read (the user's concurrency stamp), so a stale one gets 409. Disabling changes the security stamp, and every cookie request checks the user is enabled with the session's stamp, so a disabled user's live sessions end on their next request. Enabling again does not revive them. `UserDisabled` and `UserEnabled` go through the Access outbox, and Audit consumes them in S2.

## Dev login (S1-7)

For a fast offline loop, Development can sign in as one of the Keycloak realm's personas without Keycloak: `POST /api/v1/access/dev-sign-in/{persona}`. The personas have the realm's names, emails and roles (tested against `crm-realm.json`) and become users through the same store, keyed by the issuer `urn:crm:dev-login` and the persona name. The endpoint exists only when `Auth:DevLogin:Enabled` is true (the `https` launch profile sets it), and startup validation fails if it is on in any environment other than Development. API tests keep `FakeAuthHandler`; Playwright journeys sign in through Keycloak (S1-9).

## Consequences

- Entra becomes configuration (S3-5) rather than code; switching or adding an IdP needs a mapper and configuration only.
- We own protocol negative tests (audience, replay, signature wrapping) instead of relying on a vendor SDK.
- Keycloak 26.8 cannot push SCIM, so local provisioning uses a sync tool (S2B-6).
