# S1-9c evidence: sign-out at the identity provider, and Playwright journeys through Keycloak

Date: 2026-12-03 (UTC). Branch `claude/s1-9c-idp-sign-out`, stacked on S1-9b. Design: ADR-004 (sign-out), docs/testing.md (end to end).

## What was built

- **RP-initiated logout.**
  - `POST /api/v1/access/sign-out` now answers 200 with `identityProviderSignOutUrl`. Before, it answered 204. The requirement changed, so the sign-out tests were updated.
  - The URL comes from the provider's own OIDC handler (`SignOutAsync`). `OidcSignInEvents.RedirectToIdentityProviderForSignOut` hands the URL back instead of redirecting, because the SPA signs out with a fetch, which cannot follow a redirect to the provider.
  - The URL names the client, the handler's signed-out callback (`/signout-callback-oidc/{provider}`, already in the realm) and a protected state. The callback returns the browser to `/sign-in`.
  - The CRM keeps no ID token (`SaveTokens` is off), so there is no `id_token_hint`. Keycloak therefore asks the user to confirm the logout.
  - Sessions without a provider (dev login, API tests) get null. The SPA then goes straight to the sign-in page.
- **Playwright** (`@playwright/test` 1.65.2, `src/web/e2e/*.e2e.ts`):
  - `make test-e2e` (`scripts/e2e.sh`) migrates a throwaway `crm_e2e` database, builds the host, starts it on https://localhost:5001 as in Development, then runs the journeys against it and Keycloak.
  - Retries are off.
  - CI installs the Playwright Chromium and runs `make test-e2e` after `make verify`.
- **Journeys** (real OIDC redirects, persona logins on Keycloak's own form):
  1. An admin signs in, sees the shell with the name and the Users menu.
  2. A read-only user sees no Users menu, and `/admin/users` shows "Not authorised".
  3. Sign-out ends the Keycloak session too. After confirming at Keycloak, signing in again asks for the password, so no single sign-on session is left.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.1.11 (session termination) / 3.13.15 | Signing out ends the IdP session as well as the CRM session, so a shared browser does not silently sign the next person in. |
| NIST 800-171 3.1.1 / 3.1.2 / 3.1.5 | A journey proves the read-only user gets no admin menu or page through the real sign-in. |
| NIST 800-171 3.5.1 / 3.5.2 | The full OIDC code flow with PKCE against the reference IdP is under regression test in CI on every PR. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `SignOut_AfterAnOidcSignIn_ReturnsTheProvidersEndSessionUrl` | 204 with no body. Then `state` was missing, because the handler adds it only after the event, so the event now adds it. |
| `SignOut_WhenSignedIn_EndsTheSession`, `StateChangingRequest_WithTheAntiforgeryToken_Succeeds` (expected status changed from 204 to 200) | 204 |
| `session-store.spec.ts` "returns the identity provider sign-out URL when the API gives one" | `undefined` |
| `AppShell.spec.ts` "sends the browser to the identity provider to end its session too" | the test module did not load (`@/shell/leave-app` was missing) |
| Playwright journeys 1–3 | written after the API and SPA changes. The first run failed only on the test's own URL pattern (the browser shows `returnUrl=/`, not `%2F`). After that, all three pass locally against `keycloak:26.8.2`. |

## Notes

- With no `id_token_hint`, Keycloak shows a logout confirmation page. Entra ID's logout also works without a hint. Keeping the ID token only to skip that page is not worth holding a token in the session.
- The Vite dev server (`make dev`, port 5173) is not a registered redirect URI in the realm. OIDC sign-in and sign-out during development run through the host at https://localhost:5001. Dev login works from either.
