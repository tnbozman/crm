# S2A-1 evidence: repository governance as code

Status: in progress (the settings are applied by the developer). Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-1-repository-governance-as-code-e49).

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `github-settings.sh --policy-only` (in `make lint`): the ruleset files require what the story lists | "main.json is missing", "tags.json is missing" |
| `github-settings.sh` / `make check-github`: live repository matches `.github/rulesets/` and the security and Actions settings are on | Against the live repository before the change: 8 failures ([output](S2A-1/settings-check-before-2026-12-20.txt)). The `main` ruleset diff shows the current one: no approvals, no code-owner review, merge/squash/rebase allowed, no status checks, write-role bypass always |
| `ci-config.sh` J: `repo-settings.yml` is scheduled and runs `make check-github` | "repo-settings.yml is missing" |
| `github-settings.sh --policy-only`: `CODEOWNERS` covers the security-sensitive paths; `SECURITY.md` points to private reporting; `CONTRIBUTING.md` covers `make verify` and DCO; PR template has a security checklist; issue templates exist | 7 failures before the files existed. Removing `/infra/` from `CODEOWNERS` failed "does not assign an owner to /infra/" |
