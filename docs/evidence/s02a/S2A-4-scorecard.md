# S2A-4 evidence: OpenSSF Scorecard

Status: in progress. The first scan runs when `scorecard.yml` reaches `main`; the floor is then set to that score.

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `scorecard-threshold.sh <results.json>`: aggregate score at or above `.github/scorecard-floor` | Missing floor file: exit 2. A synthetic result of 6.9 against a floor of 7.0 failed and listed `Token-Permissions: 0`; 7.4 passed and asked for the floor to be raised |
| `ci-config.sh` K: `scorecard.yml` scheduled, publishes results, uploads SARIF, runs the floor check; README badge | "scorecard.yml is missing", "README.md has no Scorecard badge" |

## Decisions

- **Two jobs.** Scorecard's publishing rules allow only approved actions in the job that publishes, so the floor check runs in a second job that produces the JSON result without publishing.
- **The floor starts at 0** until the first measured score on `main`, then is raised to it in a follow-up commit and only ever raised (lowering needs an ADR).
- **Fuzzing is out of scope** (internal CRM, no parsers of untrusted binary formats); CII-Best-Practices and Maintained depend on activity and registration, not code. Checks below 10 that are in our control are fixed after the first measurement: expected Pinned-Dependencies (container images and tool installs in workflows by tag) and Token-Permissions (job-level writes that the jobs need, such as the dependency review comment).
