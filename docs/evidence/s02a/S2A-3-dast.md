# S2A-3 evidence: dynamic application security testing

Status: complete (2026-12-20). The `DAST` job's first CI run, on PR #58, passed: https://github.com/tnbozman/crm/actions/runs/50691115556/job/156418377626. The weekly authenticated run starts once this is on `main`, or can be run by hand.
Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-3-dynamic-application-security-testing-e39).

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `zap-results.sh` policy, pinned by `zap-results-test.sh` in `make lint` (synthetic reports in `scripts/checks/testdata/zap/`) | A High fails even when the Medium is accepted; an unlisted Medium fails; a Medium listed without a reason fails; a Medium accepted with a reason passes. Two bugs found on the way: an empty `rules.tsv` aborted the script, and the accepted-rule lookup compared the wrong value |
| `publish-contains-spa.sh`: `make publish` after a build contains the SPA | **Bug found while building `make dast`**: publishing after `make build` produced no `wwwroot`, so the host served 404 for `/`. The new case failed, then passed after `Crm.Host.csproj` added the built SPA to the publish list explicitly |
| `make dast` (baseline) against the published host, Production settings, no identity provider, dev login off | Clean host: no High or Medium ([report](S2A-3/zap-baseline-2026-12-20.md)). **Planted regression**: the `Content-Security-Policy` header removed from `SecurityHeaders.cs` failed with `FAIL Medium 10038 Content Security Policy (CSP) Header Not Set`. Plant reverted |
| `make dast full=1` (active API scan of every OpenAPI operation as the readonly persona, HTTPS, CI-only Development configuration) | Signed in through `dev-sign-in/readonly`; API calls returned 200, so the session held. No High or Medium ([report](S2A-3/zap-authenticated-api-2026-12-20.md)). Lows: `__Host-XSRF-TOKEN` has no HttpOnly flag (by design: the SPA reads it), HSTS not sent in Development |
| `ci-config.sh` L: `dast.yml` on PRs and weekly, running `make dast` and `make dast full=1`, job named `DAST` | "dast.yml is missing" |
| `github-settings.sh --policy-only`: `DAST` is a required check in `main.json` | Failed until `main.json` listed it |

## Decisions

- **ZAP 2.17.1 from Docker Hub** (`zaproxy/zap-stable`, the ZAP project's own image), pinned by digest. The GHCR copy is equivalent, but its blob host is not reachable from the development sandbox.
- **The baseline scans the anonymous surface the way production runs it**: `ASPNETCORE_ENVIRONMENT=Production`, no identity provider configured, dev login off, served over HTTP as behind the platform's TLS front end.
- **The weekly scan is an active API scan, not a spider.** The SPA's routes are client-side, so a spider finds little; the OpenAPI document lists every operation. It runs as the readonly persona through dev login, which only a Development configuration allows; that configuration exists only in CI.
- **Our own gate, not ZAP's exit code.** ZAP runs with `-I`; `zap-results.sh` applies the story's rule (every High, any Medium not accepted with a reason). `.zap/rules.tsv` starts empty.
- **The weekly run opens one issue** and comments on it on later failures, rather than opening one per run.
