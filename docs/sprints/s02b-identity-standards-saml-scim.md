# Sprint 2B — Identity standards: SAML 2.0 and SCIM 2.0

**Release**: R0. **Epics**: E2 (identity and access), E47 (identity federation and provisioning). Inserted after S2A. Builds on S1-6a (Keycloak in the devcontainer) and S1-6b (OIDC external login with per-issuer claim mappers).

## Goal

The CRM trusts identity only through open standards. Users sign in with OpenID Connect or SAML 2.0 from any IdP on the allow-list, and an IdP provisions, updates and deprovisions users and groups through SCIM 2.0 (RFC 7643, RFC 7644). Everything is proven locally against Keycloak, so S3 only has to add Entra ID as another configuration of the same standards.

## Demo

1. Sign in as `sales` through Keycloak over OIDC, sign out, then sign in as the same persona through Keycloak's SAML client. Both land on the same CRM user, because Keycloak sends the same stable subject and both logins are linked by an admin-approved mapping (no automatic linking by email).
2. Run `make scim-sync`: users and groups in the Keycloak realm are pushed to the CRM's `/scim/v2` endpoint; the CRM shows them.
3. Disable `delivery` in Keycloak and sync again: the CRM user is deactivated, their open session is rejected on the next request, and audit shows `user_deprovisioned` with actor = the SCIM client.
4. Run the SCIM conformance suite against the CRM and against Keycloak's own SCIM API (reference implementation): both pass the shared core cases.
5. Show the negative protocol tests: unsigned SAML response, wrong audience, replayed assertion, expired token, SCIM call without a valid token.

## Entry criteria

- S2A merged; gate G0 signed off.
- S1-6b's `Auth:IdentityProviders` configuration and `IExternalClaimsMapper` in place.
- Keycloak service at 26.8 or later (SCIM Realm API supported in 26.8, inbound only).

## Important constraint: Keycloak's SCIM direction

Keycloak 26.8's SCIM API is a SCIM **server**: other systems provision users *into* Keycloak. Keycloak does not push users *out* to applications (no outbound SCIM provisioning in 26.8). The CRM is a SCIM server too (Entra pushes into it in production). So local testing uses three pieces:

- **`make scim-sync`**: a small test client (`tools/Crm.ScimSync`, not shipped) that reads users and groups from Keycloak's SCIM API and writes them to the CRM's SCIM API. It plays the part Entra's provisioning service plays in production.
- **A conformance suite** in `Crm.Testing` that exercises a SCIM server over HTTP. It runs against the CRM (always) and against Keycloak's SCIM API (differential run, to keep the suite honest about the RFCs).
- **Entra provisioning** against the deployed test environment in S3-5, with Microsoft's SCIM validator as a second opinion.

Recheck Keycloak's release notes at kickoff: if outbound SCIM lands, replace `scim-sync` with Keycloak's own provisioning.

## Stories

Common rules (CLAUDE.md): tests first; Controller → Service → Model layering; services by interface; audit on every change; positive and negative permission tests; catalogued log events (ADR-018); `make verify` green.

### S2B-1 SAML 2.0 library spike and ADR-017 (E47)

Time-box: half a day.

Tests first: a spike test project signs in against Keycloak's SAML client with each candidate and asserts the principal's NameID and attributes.

Implement: compare open-source ASP.NET Core SAML 2.0 service-provider libraries (at least Sustainsys.Saml2 and ITfoxtec.Identity.Saml2): licence, .NET 10 support, maintenance activity, signature validation defaults, support for encrypted assertions, metadata refresh, SP-initiated single logout. Record the choice and versions from the feed in ADR-017. Delete the spike project.

### S2B-2 SAML 2.0 sign-in (E2, E47)

*As a user of an IdP that only speaks SAML, I can sign in.*

Tests first:
- `SamlResponse_Unsigned_IsRejected` and `SamlResponse_SignedByUnknownCertificate_IsRejected`.
- `SamlAssertion_WrongAudienceOrRecipient_IsRejected`, `Expired_IsRejected`, `NotYetValid_IsRejected` (clock skew bounded and configured).
- `SamlAssertion_Replayed_IsRejected` (assertion ID cache).
- `UnsolicitedResponse_IsRejected` (IdP-initiated sign-in off by default).
- `XmlSignatureWrapping_Attack_IsRejected` (use published wrapping test vectors).
- `SamlSignIn_CreatesUser_KeyedByIssuerAndNameId_WithNoPasswordHash` (persistent NameID required; transient rejected).
- `SamlAttributes_AreMappedByTheIssuersClaimMapper` (roles and groups attributes → CRM roles through the same `IExternalClaimsMapper` contract as OIDC).
- Playwright: sign in through Keycloak's SAML client as `readonly`.

Implement: `Protocol: Saml2` entries in `Auth:IdentityProviders`; SP metadata endpoint (`/saml2/metadata`, anonymous by named `HostPolicies` entry with a test, ADR-011); signing and decryption certificates from configuration (dev: generated at post-create, never committed; Azure: Key Vault); Keycloak realm gains a SAML client `crm-saml` with signed assertions and persistent NameID. The account-linking rule from ADR-004: one CRM user may have several external logins, linked only by an admin action or by SCIM `externalId`, never by matching email.

### S2B-3 SCIM 2.0 service provider: Users (E2, E47)

*As an IdP administrator I provision CRM users without anyone creating accounts by hand.*

Tests first (`Crm.Testing.Scim` conformance suite, HTTP level):
- Discovery: `GET /scim/v2/ServiceProviderConfig`, `/Schemas`, `/ResourceTypes` return RFC 7643 documents (snapshot tests).
- `POST /Users` creates a user; `userName` unique; `externalId` stored; response has `meta.location`, `meta.version` (ETag).
- `GET /Users?filter=userName eq "x"` and `externalId eq "x"`; unsupported filters return `400 invalidFilter`; paging with `startIndex` and `count`, capped.
- `PATCH /Users/{id}` with `replace active false` deactivates; `add`/`remove` on emails and name; Entra's PATCH quirks covered by fixtures captured from its documentation (verify current behaviour).
- `PUT /Users/{id}` replaces; `DELETE` soft-deletes and is idempotent.
- Errors use the SCIM error schema (`application/scim+json`), not RFC 9457, on `/scim` routes only.
- `DeactivatedUser_SessionRejected_OnNextRequest` (security stamp) and `DeactivatedUser_CannotSignIn`.
- Every change is audited with actor = the provisioning client and emits `UserProvisioned`, `UserUpdated`, `UserDeprovisioned` integration events.

Implement: SCIM controllers and services in the Access module (`/scim/v2/...` routes outside `/api/v1`), mapping between SCIM resources and `User` in `Mapping/`; `IScimFilterParser` with a small, tested grammar (equality, `and`, `pr`); a SCIM-specific problem writer composed into the exception handler for `/scim` routes.

### S2B-4 SCIM 2.0 service provider: Groups (E2, E47)

Tests first:
- `POST /Groups`, `PATCH` add/remove members, `DELETE`; membership changes are audited and emit `GroupMembershipChanged`.
- `Group_MappedToRole_GrantsRole` via an admin-maintained mapping table (group `externalId` → CRM role); unmapped groups are stored but grant nothing (negative test).
- `RoleGrantedByGroup_IsRemoved_WhenMemberRemoved`.
- Large group PATCH (1,000 members) completes within the agreed time and in one transaction.

Implement: groups in the Access module; role mapping admin API (Admin policy, negative tests). Teams and business units from groups arrive in S12-1.

### S2B-5 SCIM client authentication (E47)

*As the security officer I want provisioning credentials to be governed like any other.*

Tests first:
- `ScimCall_WithoutToken_401`, `WithUserToken_403`, `WithTokenFromUnknownIssuer_401`, `WithWrongAudience_401`, `WithoutScimScopeOrRole_403`.
- `ScimCalls_AreRateLimitedPerClient`.

Implement: SCIM routes accept only OAuth 2.0 bearer tokens (client credentials) validated as JWTs from an allow-listed issuer with audience `crm-scim` and role `Scim.Provision` (Keycloak service-account client `crm-scim-sync` in dev). **Verify** what Entra provisioning supports for non-gallery apps at S3 kickoff (OAuth client credentials versus a long-lived secret token). If only a secret token is available, ADR-017a records the exception: token held in Key Vault, stored hashed in the CRM, scoped to SCIM routes, rotated every 90 days, alert on use from unexpected IPs.

### S2B-6 `make scim-sync` and the differential conformance run (E47)

Tests first:
- `ScimSync_IsIdempotent` (two runs, no changes the second time).
- `ScimSync_DeprovisionsUsersDisabledInKeycloak`.
- Conformance suite tagged `ScimReference` runs against Keycloak's SCIM API (realm toggle on in `crm-realm.json`) for the cases Keycloak supports (skip list documented with the reason, for example bulk, sorting and ETags, which Keycloak 26.8 does not support).

Implement: `tools/Crm.ScimSync` console app (reads Keycloak SCIM, writes CRM SCIM, both with client credentials), `make scim-sync`, CI job running the conformance suite against the CRM with Keycloak as a service container.

## Compliance evidence

`docs/evidence/s02b/`: ADR-017 (SAML library), negative protocol test output, SCIM conformance report (CRM and Keycloak), deprovisioning demo log with the audit entries, claim-mapping table.
Matrix rows: NIST 3.1.1 and 3.1.2 (authorised users, account management through the IdP), 3.5.1–3.5.2 (identification and authentication via federation), 3.9.2 (accounts disabled at personnel termination via SCIM), 3.1.12 (session control); Essential Eight restrict administrative privileges (role grants follow IdP groups and are audited).

## Gate G1: identity standards

- [ ] OIDC and SAML sign-in pass against Keycloak, including all negative tests
- [ ] SCIM conformance suite green against the CRM; differential run against Keycloak recorded
- [ ] Deprovisioning ends the session on the next request
- [ ] No vendor SDK in the sign-in path; Entra is only configuration
- [ ] Developer and security officer sign-off in `docs/evidence/s02b/gate-g1.md`

## Definition of done

Stories ticked; demo performed; gate G1 signed off; `make verify` green on `main`; ADR-004 and ADR-017 updated; retrospective appended.

## Claude kickoff prompt

```
Read CLAUDE.md, docs/architecture.md (§6 identity) and docs/sprints/s02b-identity-standards-saml-scim.md.
Check entry criteria, and check Keycloak's latest release notes for any change to SCIM direction or support.
Order: S2B-1, S2B-5, S2B-3, S2B-4, S2B-6, S2B-2 (SCIM before SAML because provisioning is the bigger control).
Start S2B-1 as a time-boxed spike. Then for S2B-5 write the first failing negative test.
```

## Retrospective

_(append notes here)_
