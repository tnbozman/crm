## What and why

<!-- The story ID (for example S5-2) or issue, and a short summary of the change. -->

## Tests

- [ ] Tests written first, seen failing, now passing; no skipped tests added
- [ ] `make verify` green locally

## Security checklist

- [ ] No secrets, tokens, internal hostnames, tenant IDs or real personal data (code, tests, fixtures, docs, logs)
- [ ] New or changed endpoints require authorisation, with a negative test for the user who must not have access
- [ ] Input validated at the boundary; errors are problem details with no stack traces
- [ ] Data changes are audited; log events are declared and hold no personal data beyond IDs
- [ ] New dependencies are needed, pinned, on the licence allow-list and free of known vulnerabilities
- [ ] Workflow changes: actions pinned by SHA, least-privilege `permissions`, no untrusted input in `run:`
- [ ] Compliance evidence and docs updated where the story asks for them
