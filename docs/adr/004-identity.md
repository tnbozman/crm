# ADR-004: Identity is standards-based and IdP-agnostic

- Status: Proposed (revision 2, December 2026). Accept when S1-6b is done; S2B adds SAML and SCIM.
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

## Consequences

- Entra becomes configuration (S3-5) rather than code; switching or adding an IdP needs a mapper and configuration only.
- We own protocol negative tests (audience, replay, signature wrapping) instead of relying on a vendor SDK.
- Keycloak 26.8 cannot push SCIM, so local provisioning uses a sync tool (S2B-6).
