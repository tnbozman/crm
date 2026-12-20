# S2A-1 evidence: repository governance as code

Status: in progress (the settings are applied by the developer). Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-1-repository-governance-as-code-e49).

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `github-settings.sh --policy-only` (in `make lint`): the ruleset files require what the story lists | "main.json is missing", "tags.json is missing" |
| `github-settings.sh` / `make check-github`: live repository matches `.github/rulesets/` and the security and Actions settings are on | Against the live repository before the change: 8 failures ([output](S2A-1/settings-check-before-2026-12-20.txt)). The `main` ruleset diff shows the current one: no approvals, no code-owner review, merge/squash/rebase allowed, no status checks, write-role bypass always |
| `ci-config.sh` J: `repo-settings.yml` is scheduled and runs `make check-github` | "repo-settings.yml is missing" |
| `github-settings.sh --policy-only`: `CODEOWNERS` covers the security-sensitive paths; `SECURITY.md` points to private reporting; `CONTRIBUTING.md` covers `make verify` and DCO; PR template has a security checklist; issue templates exist | 7 failures before the files existed. Removing `/infra/` from `CODEOWNERS` failed "does not assign an owner to /infra/" |

## Settings the developer applies

Claude does not change repository settings (CLAUDE.md). Run these as a repository admin, after PR #50 (which adds the
`Dependency review` and `Workflow lint` checks) is merged, then run `make check-github` and paste the output below.

```bash
R=tnbozman/crm
# 1. Replace the main ruleset (id 27638443) with .github/rulesets/main.json, and add the tag ruleset.
gh api -X PUT "repos/$R/rulesets/27638443" --input .github/rulesets/main.json
gh api -X POST "repos/$R/rulesets" --input .github/rulesets/tags.json
# 2. Squash merges only (the ruleset requires linear history and signed commits; GitHub signs squash commits).
gh api -X PATCH "repos/$R" -F allow_squash_merge=true -F allow_merge_commit=false -F allow_rebase_merge=false \
  -F delete_branch_on_merge=true -f squash_merge_commit_title=PR_TITLE -f squash_merge_commit_message=PR_BODY
# 3. Private vulnerability reporting and Dependabot alerts (secret scanning, push protection and security updates are on).
gh api -X PUT "repos/$R/private-vulnerability-reporting"
gh api -X PUT "repos/$R/vulnerability-alerts"
# 4. Actions: read-only default token, Actions cannot approve PRs, SHA-pinned actions only,
#    and every outside contributor's fork PR waits for approval before workflows run.
gh api -X PUT "repos/$R/actions/permissions/workflow" -f default_workflow_permissions=read -F can_approve_pull_request_reviews=false
gh api -X PUT "repos/$R/actions/permissions" -F enabled=true -f allowed_actions=all -F sha_pinning_required=true
gh api -X PUT "repos/$R/actions/permissions/fork-pr-contributor-approval" -f approval_policy=all_external_contributors
```

5. **`REPO_SETTINGS_TOKEN`** for the weekly drift check: Settings > Developer settings > Fine-grained tokens >
   Generate. Repository access: only `tnbozman/crm`. Permissions, all read-only: Administration, Metadata,
   Secret scanning alerts, Dependabot alerts. Expiry: 90 days (a calendar reminder to rotate). Save it as the Actions
   secret `REPO_SETTINGS_TOKEN` (Settings > Secrets and variables > Actions), then run the *Repository settings*
   workflow once by hand.
6. **Done-when drift test**: temporarily set `required_approving_review_count` to 0 in the main ruleset (UI), run
   `make check-github` and save the failing output, then restore with step 1 and save the passing output.

### Effects to expect

- **Claude's PRs are opened under your account**, and GitHub does not let an author approve their own PR. Merge them
  with the admin bypass ("Merge without waiting for requirements to be met"), which the ruleset allows only through a
  PR. Nobody, admin included, can push to `main` directly.
- **Merge commits stop.** Stacked PRs are rebased onto `main` after each squash merge (Claude does this).
