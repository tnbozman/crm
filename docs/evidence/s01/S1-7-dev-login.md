# S1-7 evidence: dev login

Date: 2026-12-03 (UTC). Branch `claude/s1-7-dev-login`, stacked on S1-6b-2. Design: ADR-004 "Dev login".

## What was built

- `DevPersonas`: the six synthetic personas of the Keycloak realm, with the same usernames, names, `@crm.example` emails and roles.
- `POST /api/v1/access/dev-sign-in/{persona}` (policy `Access:SignIn`):
  - It signs the persona in through `IExternalSignInService.SignInPersonaAsync`, which uses the user store that OIDC sign-ins use. The external login key is `urn:crm:dev-login` + the persona name.
  - It answers 204 with the session cookie.
  - An unknown persona gets 404, and a disabled persona user gets 403.
- **Off by default:**
  - `Auth:DevLogin:Enabled` is false unless the `https` launch profile (`make dev`) sets it.
  - When it is false, `DevLoginConvention` removes the controller, so the route does not exist.
  - `AuthOptionsValidator` fails startup when it is true in any environment other than Development.
  - The sign-in service throws if it is asked for a persona while dev login is off (defence in depth).
- `ExternalSignInService` now has one core for both entry points, so OIDC and dev login create, refresh, reject and log users the same way (`crm.access.sign_in_succeeded` with protocol `DevLogin`).

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.4.1 / 3.4.2 (baseline configuration), 3.4.6 (least functionality) | The development shortcut is absent from the route table unless explicitly enabled, and the host will not start with it enabled outside Development (tested for Production, Staging and Test-Prod). |
| NIST 800-171 3.5.1 (identification) | Dev-login users are ordinary external-login users with their own issuer, so they never collide with Keycloak or Entra users, and they hold no password. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `DevLogin_InAnyOtherEnvironment_FailsStartupValidation` (Production, Staging, Test-Prod), `DevLogin_InDevelopment_IsAllowed` | `AuthOptions` had no `DevLogin` |
| `DevPersonas_MatchTheKeycloakRealmPersonas` | `DevPersonas` did not exist |
| `DevLogin_InDevelopmentWithFlag_SignsInSelectedPersona` (then `/me` shows Sam Sales, Sales) | 404: no controller |
| `DevLogin_SamePersonaTwice_IsTheSameUser`, `DevLogin_UnknownPersona_Returns404` | 404: no controller |
| `DevLogin_Endpoint_NotMapped_WhenDisabled` | passed when written, before the controller existed; it now guards the convention |

`make verify` green locally on PostgreSQL 18.
