# S1-6a evidence: Keycloak identity provider in the devcontainer

Date: 2026-12-03 (UTC). Branch `claude/s1-6a-keycloak-devcontainer`, stacked on the PostgreSQL change (ADR-020). Design: ADR-004 (identity), `docs/environment.md` §2a.

## What the devcontainer now has

- A `keycloak` compose service, `quay.io/keycloak/keycloak:26.8.2` (latest 26.8 patch on the registry on 2026-12-03), `start-dev --import-realm`. It publishes no ports, VS Code forwards `keycloak:8080` to localhost only, and its health check asks the management interface for `/health/ready`. The app container waits for it to be healthy.
- `.devcontainer/keycloak/crm-realm.json`, the `crm` realm as code:
  - the confidential OIDC client `crm-web`, which allows the authorization code flow only, with PKCE S256, an exact redirect URI `https://localhost:5001/signin-oidc` (since S1-6b, `/signin-oidc/keycloak-oidc`) and a `roles` claim from realm roles;
  - realm roles equal to `Crm.SharedKernel.Security.Roles`;
  - one synthetic persona per role;
  - self-registration, password reset and email login off;
  - brute-force protection on.
- Issuer and hostnames as verified: the issuer is `http://localhost:8080/realms/crm` for both the browser and the back channel, and the token and JWKS endpoints resolve to `http://keycloak:8080` from the app container (settings in `docs/environment.md` §2a).
- `make keycloak-export`, which saves admin-console changes back to the file in curated form.
- `make doctor` checks discovery and persona sign-in.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.5.1 / 3.5.2 (identification and authentication) | Developers and tests authenticate through a standards-based IdP (OIDC, code flow + PKCE) exactly as production will through Entra, so the CRM never needs a local password path (S1-6b). |
| NIST 800-171 3.13.10 (key and secret management) / public repository rule | The only secret-like values in the realm are the published development-only ones; the check fails on any other secret, private key, user or non-`crm.example` email. |
| NIST 800-171 3.4.1 / 3.4.2 (baseline configuration) | The IdP's configuration is code, reviewed in PRs and checked in `make lint`; exports are normalised so diffs stay reviewable. |

## Tests (first failure, then green)

| Check | First failure |
| --- | --- |
| `scripts/checks/keycloak-config.sh` (in `make lint`) | `docker-compose.yml has no keycloak service`; `devcontainer.json does not forward "keycloak:8080"`; `crm-realm.json is missing or not valid JSON` |
| `scripts/checks/keycloak-signin.sh` (in `make doctor`), run from a container on the compose network | First run of the composed service: the health check stayed unhealthy because Keycloak could not read a realm file written with mode 0600 (`Permission denied`); `make keycloak-export` now writes 0644 |

Output of the sign-in check against the composed service:

```
ok: admin signed in (roles: Admin)
ok: auditor signed in (roles: Auditor)
ok: delivery signed in (roles: Delivery)
ok: finance signed in (roles: Finance)
ok: readonly signed in (roles: ReadOnly)
ok: sales signed in (roles: Sales)

keycloak-signin: all personas signed in; wrong password and missing PKCE refused.
```

`make doctor`: `ok: Keycloak crm realm reachable; every persona signs in with code + PKCE`. A `make keycloak-export` round trip leaves only Keycloak's default attributes as additions and passes the config check.

## Not done here

- CI does not start Keycloak yet. S1-6b adds it as a service container for the OIDC integration tests.
- The SAML client `crm-saml`, the service accounts `crm-scim-sync` and `crm-integration-test`, and the SCIM Realm API toggle arrive with S2B and S1-6b.
- Developer demo: sign in to the account console at `http://localhost:8080/realms/crm/account` as a persona from a rebuilt devcontainer.
