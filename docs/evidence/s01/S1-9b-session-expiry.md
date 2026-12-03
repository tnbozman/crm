# S1-9b evidence: session expiry

Date: 2026-12-03 (UTC). Branch `claude/s1-9b-session-expiry`, stacked on S1-9a. Design: architecture §6 (session), ADR-004.

## What was built

- **Server idle timeout.**
  - The CRM session ends `Auth:Session:IdleTimeout` after the last request. The default is 15 minutes, which the business owner confirmed on 2026-12-03.
  - Every authenticated request renews the cookie. The framework's sliding renewal waits until half the window has passed, which would end sessions up to half the window early, so it is turned off.
  - Startup validation refuses a value outside 1 minute to 8 hours.
  - `/api/v1/access/me` returns `idleTimeoutSeconds`, so the SPA uses the server's value rather than a copy.
- **SPA** (`src/web/src/shell/SessionTimeout.vue`, mounted only while signed in):
  - Keyboard and pointer activity count as use. They restart the idle clock and renew the server session through `/me`, at most once a minute.
  - Two minutes before the timeout, an alert dialog offers "Stay signed in". Stray key presses do not dismiss it.
  - At the timeout, the SPA forgets the user, ends the server session if it is still alive, and opens the sign-in page with the return URL. The page explains that the session ended after N minutes without activity.
  - Any API call that answers 401 while signed in also returns to sign-in. This covers a session the server ended first.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.1.10 (session lock) / 3.1.11 (session termination) | The session ends after a defined idle period, enforced by the server and announced by the SPA beforehand. The period is configuration, and startup refuses an unsafe value. |
| NIST 800-171 3.13.15 (session authenticity) | After expiry the cookie is no longer accepted (401), and the SPA drops all signed-in state. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `Me_ReportsTheIdleTimeout_SoTheSpaCanWarnBeforeIt` | `MeResponse` had no `IdleTimeoutSeconds` (compile error) |
| `Session_IdleLongerThanTheTimeout_IsRejected` | 200 after 16 idle minutes: the cookie lasted 8 hours |
| `Session_IdleTimeout_IsConfigurable` | 200 after 6 idle minutes with a 5-minute setting |
| `Session_IsRenewedByEveryRequest` | passed before the change too (8 hours); it guards the renewal now that the window is short |
| `SessionIdleTimeout_OutsideOneMinuteToEightHours_FailsStartupValidation` (0, negative, 8h01) | no validation failure |
| `SessionTimeout.spec.ts`: warning at 13 minutes; stay signed in; sign-in page with reason at 15; activity postpones and renews; renewal at most once a minute; 401 returns to sign-in; axe while warning | no warning dialog; route stayed `home` |

The server tests use `FakeTimeProvider`, which the cookie handler reads from the container. The SPA tests use Vitest fake timers.

## Not done here

- RP-initiated logout at the IdP, and the Playwright journeys through Keycloak (S1-9c).
