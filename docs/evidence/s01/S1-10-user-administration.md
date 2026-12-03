# S1-10 evidence: user administration API

Date: 2026-12-03 (UTC). Branch `claude/s1-10-user-administration`, stacked on S1-9c. Design: ADR-004, ADR-009 (integration events), ADR-011.

## What was built

- **`/api/v1/access/users`**, policy `Admin`:
  - `GET` lists every user: ID, display name, email, disabled, last sign-in and `version`.
  - `POST {id}/disable` and `POST {id}/enable` take `{ "version": "…" }`, the version the admin read.
- **Optimistic concurrency.** The version is the user's concurrency stamp, which changes with each disable or enable. The service refuses a stale version, and EF Core checks the stamp again in the `UPDATE`. Either case gives 409, through the new `ConflictException`, mapped and tested in the exception handler.
- **No self-lockout.** An admin cannot disable their own account (409).
- **Events.** `UserDisabled` and `UserEnabled` (IDs only, `Crm.Mediator.Contracts.Access`) are written to the Access outbox in the same transaction. Audit consumes them in S2.
- **Security stamp check.**
  - Disabling a user changes their security stamp.
  - On every cookie-authenticated request, `ISessionValidator` checks that the user exists, is enabled and still has the session's stamp. Otherwise the session is rejected and the cookie cleared, so the response is 401.
  - Enabling a user again does not revive sessions from before the disable.
  - The validator depends only on the DbContext, so authentication does not fix the request's current user too early. That was the S1-6b `/me` defect.
- **Roles.** Roles come from the IdP with each sign-in and are not stored, so the list shows none. SCIM groups arrive in S2B. Today the IdP is the only place to change a role.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.1.1 / 3.1.2 / 3.1.5 (authorised access, least privilege) | Only admins can list or change users. Negative tests cover Sales, Auditor and ReadOnly for both list and disable, and the user is unchanged afterwards. |
| NIST 800-171 3.5.1 / 3.5.2, 3.1.11 | A disabled user cannot sign in (S1-6b), and their existing sessions end on the next request. |
| NIST 800-171 3.3.1 / 3.3.2 | Every disable and enable emits an integration event through the transactional outbox for the S2 audit trail. |
| E8 ML3 restrict administrative privileges (application part) | Admin actions sit behind one role policy, and an admin cannot lock out their own account by mistake. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `ConflictException_IsConvertedTo409ProblemDetails` | 500: the exception was unmapped (after a compile error, because the type did not exist) |
| `UsersControllerTests` (list as admin; list and disable as Sales, Auditor, ReadOnly give 403 and change nothing; disable publishes `UserDisabled` and changes the version; disable changes the security stamp; stale version 409; own account 409; no version 400; enable publishes `UserEnabled`) | 404: no controller |
| `DisableUser_Unknown_Returns404` | passed before the controller existed (route missing). It now pins the service's NotFoundException. |
| `DisabledUser_ExistingSession_IsRejectedOnTheNextRequest`, `SessionOfAUserWhoseStampChanged_IsRejected_EvenOnceEnabledAgain` (a real dev-login cookie) | 200: the cookie was only checked for expiry |
| `EndpointPolicyTests` | the new test-only `/conflict` endpoint had to be added to that test's list of policy-less test endpoints |
