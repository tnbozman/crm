# S1-9a evidence: sign-in page, session store, route guards and shell

Date: 2026-12-03 (UTC). Branch `claude/s1-9-frontend-session`, stacked on S1-8. Design: architecture §6 (session), ADR-004, ADR-011.

## What was built

- **`GET /api/v1/access/sign-in-options`** (policy `Access:SignIn`, so anonymous). It lists the allow-listed identity providers by scheme name and label (`Auth:IdentityProviders:n:DisplayName`, which defaults to the name), and the six Development personas only when dev login is on. It returns names only: no client IDs, authorities or secrets.
- **API client** (`src/web/src/api/client.ts`): `apiSend` makes typed POST, PUT, PATCH and DELETE calls. It sends `X-XSRF-TOKEN` from the `__Host-XSRF-TOKEN` cookie that S1-8 issues. `devSignIn` calls the dev-login endpoint, which has no generated type because the host removes it unless dev login is on.
- **Session store** (`features/access/session-store.ts`): it loads `/api/v1/access/me` once, and concurrent callers share the request. A 401 makes the session anonymous. It exposes the user and their roles, and signs out through the API.
- **Route guard** (`router/guard.ts`):
  - Every route needs a signed-in user unless it is marked `public`, as with the API's fallback policy.
  - Anonymous visitors go to `/sign-in?returnUrl=<where they were going>`.
  - A signed-in user without one of a route's `roles` goes to `/not-authorised`.
  - A signed-in user is sent away from the sign-in page.
- **Sign-in page:**
  - A link per provider to `/api/v1/access/sign-in/{provider}?returnUrl=…`.
  - The return URL must be a path in the app. Anything else, such as `//host` or `/\host`, becomes `/`. The API checks the same thing for OIDC.
  - When dev login is on, a button per persona.
- **Shell:**
  - The main navigation lists the routes whose `roles` the user holds.
  - The user menu shows the signed-in user's name and a sign-out button. Sign-out ends the CRM session and returns to the sign-in page.
  - Anonymous visitors see neither the navigation nor the user menu.
  - `/admin/users` is an Admin-only placeholder until S1-10.

The guard and navigation only keep the UI from offering what the API would refuse. Authorisation stays on the server.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.1.1 / 3.1.2 (authorised access) | Routes need a session. Admin pages and menu items need the Admin role, which mirrors the API policies (negative tests for ReadOnly). |
| NIST 800-171 3.13.8 / 3.13.15 (session authenticity) | Mutations carry the antiforgery token. The return URL cannot leave the app (no open redirect). |
| NIST 800-171 3.4.6 (least functionality) | The sign-in page offers dev personas only when the host has dev login on, and that is refused outside Development (S1-7). |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `SignInOptions_Anonymous_ListsTheAllowedProviders_AndNoPersonas_WhenDevLoginIsOff`, `SignInOptions_WhenDevLoginIsOn_ListsThePersonas` | 401: no such endpoint, so the `/api` catch-all asked for sign-in |
| `client.spec.ts` "sends the X-XSRF-TOKEN header from the antiforgery cookie on mutations" | `apiSend is not a function` |
| `session-store.spec.ts` (loads `/me` and exposes roles; 401 is anonymous; loads once; sign-out) | `./session-store` did not exist |
| `guard.spec.ts` (redirect to sign-in with return URL; role missing goes to not-authorised; admin allowed; signed-in user leaves sign-in) | routes had no names: `expected undefined to be 'sign-in'` |
| `SignInView.spec.ts` (provider link with return URL; foreign return URL ignored; persona sign-in; no personas when off; axe) | no provider link |
| `return-url.spec.ts` | passed when written, after the view's foreign-URL test had driven the function |
| `AppShell.spec.ts` (navigation hides Users without Admin; admin sees it; user's name shown; sign-out; nothing for anonymous; axe) | no `navigation` landmark |

## Not done here

- Session expiry: idle timeout with a warning, and returning to sign-in on any 401 (S1-9b). The 15-minute idle limit still needs the business owner to confirm it.
- RP-initiated logout at the IdP, and the Playwright journeys through Keycloak (S1-9c).
