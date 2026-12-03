# S1-6b evidence: Access module and external OIDC sign-in

Date: 2026-12-03 (UTC). Branch `claude/s1-6b-access-module`, stacked on S1-6a (Keycloak) and the PostgreSQL change (ADR-020). Design: ADR-004 (identity, "As built"), ADR-011 (API access defaults). Built in two parts: S1-6b-1 (users, external logins, claims mappers) and S1-6b-2 (OIDC, session, endpoints, Keycloak in CI).

## What was built

- The Access module (`src/Modules/Crm.Access`), schema `access`: ASP.NET Core Identity's user store for external logins only (`IdentityUserContext<User, Guid>`), every password refused by `NoPasswordsValidator`, `PasswordHash` always null.
- `ExternalSignInService`: users are found by issuer + subject, never by email; the first sign-in creates the user and writes `AccessUserCreated` (IDs only) to the module outbox; a disabled user is refused.
- `IExternalClaimsMapper` with Keycloak and Entra implementations: IdP roles map to CRM roles; unknown roles are dropped and logged (`crm.access.unknown_role_dropped`).
- One generic OpenID Connect scheme per `Auth:IdentityProviders` entry (`Microsoft.AspNetCore.Authentication.OpenIdConnect`, no vendor SDK). It uses the code flow with PKCE, requires a nonce, checks issuer and audience strictly and saves no tokens. Each provider has its own callback path. PAR is used where the IdP advertises it.
- `AuthOptionsValidator` with `ValidateOnStart`: startup fails on an incomplete, duplicate or plain-HTTP provider outside Development, and on the Keycloak provider outside Development.
- The CRM session cookie `__Host-crm-session` replaces the S0 `NoSignIn` placeholder. Anonymous calls get 401 and forbidden ones 403, never a redirect.
- `OidcSignInEvents`: the validated ID token becomes the CRM principal (user ID, display name, roles, provider, security stamp only). Rejections and protocol failures redirect with a reason code and are logged without token details.
- Endpoints: `GET /api/v1/access/sign-in/{provider}` (local return URLs only), `POST /api/v1/access/sign-out`, `GET /api/v1/access/me`, and a `SignedIn` policy for a user's own account.
- `appsettings.Development.json` names the devcontainer Keycloak (published development values only). CI starts Keycloak with the realm as code, runs the realm sign-in check and runs the OIDC integration test.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.5.1 / 3.5.2, E8 ML3 MFA | Users sign in only through an allow-listed IdP over OIDC (code + PKCE). MFA is enforced at the IdP (Entra Conditional Access in production). |
| NIST 800-171 3.5.10 (cryptographically protected passwords) | The CRM stores no passwords at all: no password column in use, the password validator refuses every password, and no password, registration or login routes exist. |
| NIST 800-171 3.1.1 / 3.1.2 (authorised access) | Every endpoint needs a named policy. The only anonymous Access endpoint starts a sign-in. External logins are keyed by issuer + subject, so an email match never links accounts across IdPs. |
| NIST 800-171 3.3.1 / 3.3.2 (audit events) | Sign-in success and failure, and dropped roles, are catalogued security events (2001, 2002, 2010) with IDs only. |
| NIST 800-171 3.13.8 / 3.13.15 (session authenticity) | `__Host-` session cookie: HttpOnly, Secure, SameSite=Lax. Nonce, state and PKCE are checked on every callback. |
| NIST 800-171 3.4.2 (baseline configuration) | Invalid identity configuration fails startup in every environment, and Keycloak is refused outside Development. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `IdentityProviderRegistrationTests` (scheme options, validation, ValidateOnStart) | `AccessAuthentication` did not exist; then `oidc.Scope` was `openid, "openid profile", email` (the library's `OpenIdProfile` constant is two scopes) |
| `AuthenticationSchemeTests.DefaultScheme_IsTheCrmSessionCookie_FromTheAccessModule` | default scheme was `NoSignIn` |
| `OidcSignInEventsTests` (principal replaced; disabled user fails; failures redirect with a code; protocol failure logged without the message) | `OidcSignInEvents` did not exist |
| `MeControllerTests.GetMe_ReturnsTheSignedInUsersProfile_AndSessionRoles` | 404 after the controller existed. The OIDC handler builds its events on every request, before authentication, and the events' constructor resolved the sign-in service, which fixed that request's `ICurrentUser` as anonymous. The events now resolve the service only when a token arrives. |
| `SessionControllerTests` (redirect with code, PKCE and nonce; unknown provider 404; external return URLs 400; sign-out 204; anonymous 401) | the controller did not exist (404) |
| `PasswordEndpointTests` (route table and POSTs to Identity API paths) | passed when written: they guard against a future `MapIdentityApi` or similar |
| `IdTokenWithWrongAudience_IsRejected`, `IdTokenWithWrongNonce_IsRejected` | passed when written: they pin the configured validation |
| `KeycloakSignInTests` (personas `sales` and `auditor` through the real realm: challenge, login form, code redemption, `/me` roles) | the login page answered 400 `cookie_not_found`: .NET's `CookieContainer` withholds Keycloak's `Secure` cookies over `http://localhost`, which browsers and curl treat as secure. The test's browser now keeps its own cookie jar. |
| `DevelopmentHost_OffersTheDevcontainerKeycloak_AsAnIdentityProvider` | failed with `appsettings.Development.json` removed |

The Keycloak test runs when `CRM_KEYCLOAK_URL` is set (devcontainer and CI) and is skipped with that reason otherwise. It ran green locally against `keycloak:26.8.2` with the realm from `.devcontainer/keycloak`.

## Not done here

- User disable and enable by an admin, and ending a disabled user's live session through the security stamp: S1-10.
- Signing out at the IdP (RP-initiated logout): with the frontend session, S1-9.
- SAML 2.0 and SCIM: S2B.
