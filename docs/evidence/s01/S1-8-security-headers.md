# S1-8 evidence: security headers and session hardening

Date: 2026-12-03 (UTC). Branch `claude/s1-8-security-headers`, on the Sprint 1 branch after S1-7. Design: architecture §6 (session), ADR-004.

## What was built

- **`UseCrmSecurityHeaders`** (`src/Crm.Host/Security/SecurityHeaders.cs`). It adds headers when every response starts, so API responses, the SPA shell, static files and error responses all carry them:
  - `Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'`. There is no inline script or style and no eval, because Vite emits same-origin files.
  - `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy` (camera, microphone, geolocation, payment and USB all off) and `Cross-Origin-Opener-Policy: same-origin`.
- **HSTS** outside Development: one year, with subdomains, and no host exempted.
- **No CORS.** No policy is registered, so a cross-origin call never gets `Access-Control-Allow-*` headers.
- **Session cookie** `__Host-crm-session`: Secure, HttpOnly, SameSite=Strict, Path=/ and no Domain. It is set on the IdP callback. The SPA's own calls are same-site, so they carry it.
- **Antiforgery** (`AntiforgeryProtection`):
  - Safe `/api` responses over HTTPS refresh a readable `__Host-XSRF-TOKEN` cookie (Secure, SameSite=Strict), next to an HttpOnly `__Host-crm-antiforgery` cookie.
  - A POST, PUT, PATCH or DELETE authenticated by the session cookie must send the token in `X-XSRF-TOKEN`. Otherwise it gets 400 problem details.
  - Requests not authenticated by the session cookie carry no ambient credential, so they are not checked: an anonymous sign-in start, or `FakeAuthHandler` in API tests.
- **Vite dev server:** the same policy, plus `'unsafe-inline'` styles for the `<style>` tags Vite injects and its HMR websocket. This applies to Development only. The host never sends that policy.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.13.8 / 3.13.15 (session and transmission protection) | HSTS; `__Host-` cookies that are Secure, HttpOnly where possible and SameSite=Strict; antiforgery on state-changing session calls. |
| NIST 800-171 3.14.2 (malicious code protection), OWASP ASVS V14.4 | A strict CSP with no inline script or eval, `nosniff`, framing denied (clickjacking), COOP. |
| NIST 800-171 3.4.6 / 3.4.7 (least functionality) | No CORS, Permissions-Policy turns off unused browser features, and no Referer leaks. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `Responses_IncludeSecurityHeaders` (health, SPA shell, unknown `/api` route) | `Content-Security-Policy is missing` |
| `Responses_OverHttps_IncludeHsts_OutsideDevelopment` | `Strict-Transport-Security is missing` |
| `Cookies_AreSecureHttpOnlySameSiteStrict` | the session cookie said `samesite=lax` |
| `StateChangingRequest_WithoutAntiforgeryToken_Returns400or403` | sign-out without a token returned 204 |
| `StateChangingRequest_WithTheAntiforgeryToken_Succeeds` | there was no `__Host-XSRF-TOKEN` cookie |
| `Cors_IsDisabled_ForUnknownOrigins` (GET and preflight) | passed when written: it guards against a future `AddCors` |

The first green run broke every host test that uses plain HTTP: the antiforgery library refuses to write a Secure cookie over HTTP. Tokens are now issued only over HTTPS. The session cookie is never sent over HTTP either.

The OIDC end-to-end test against Keycloak still passes with SameSite=Strict.

## Follow-up recorded

- Production sits behind Azure's TLS front end. The host must apply forwarded headers (`X-Forwarded-Proto`) so that requests count as HTTPS; otherwise antiforgery tokens are not issued. This belongs to the deployment story (S3), which configures the trusted proxy.
- The SPA's API client sends `X-XSRF-TOKEN` (S1-9).
