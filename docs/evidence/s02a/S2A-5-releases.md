# S2A-5 evidence: signed and attested releases

Status: complete in code (2026-12-20). The first release, its `verify-release.sh` output (pass and tampered fail) and the demo need the developer to push a tag once PRs #50 to this one are merged.
Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-5-signed-and-attested-releases-e39-e49).

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `HealthVersionTests`: anonymous health returns the version and no commit; a signed-in user also gets the commit | Both failed with `KeyNotFoundException` (no `version`) before `BuildInfo` and the new `HealthResponse` |
| `version-stamp.sh <dir> <version> <sha>` | Expecting 9.9.9 against a 1.2.3 publish failed ("is '1.2.3+…', expected 9.9.9+…"). `make publish` now passes `-p:Version` explicitly (default `0.0.0-dev`). It had already worked through the environment, because GNU make exports command-line variables and MSBuild reads them as properties; the explicit flag removes that accident |
| `pr-title.sh`, tested by `pr-title-test.sh` (in `make lint`) | 10 cases. Before the script existed, all ran with exit 127 |
| `release-notes.sh`, tested by `release-notes-test.sh` (in `make lint`) on a throwaway repository | Failed before the script existed. The test's first "merge" was an empty ordinary commit, which is not what squash and merge history look like. It now makes a real `--no-ff` merge (a test fixture fix; the requirement is unchanged). Then failed on how other types were labelled, and was fixed |
| `ci-config.sh` M: `pr-title.yml` passes the title through `env`; every Dependabot ecosystem uses the `build(deps)` prefix | "pr-title.yml is missing", and the Dependabot prefix check failed |
| `ci-config.sh` N: `release.yml` runs on `v*` tags only, runs verify, a stamped publish, the SBOMs and the release notes, and grants `id-token: write` and `attestations: write` to exactly one job | "release.yml is missing". A planted `branches: [main]` trigger failed "must not run on branch pushes" |
| zizmor on `release.yml` | `cache-poisoning` (high) on `setup-node` in a tag-triggered workflow: the package-manager cache is now off in the release build |
| `verify-release.sh <tag>` | Not runnable before the first release. It includes its own negative control: a copy of the zip with one byte flipped must fail `gh attestation verify` |

## Decisions

- **Two jobs.** The build job is read-only. Only the release job can mint OIDC tokens, write attestations and create the release (`contents: write`). It runs in the `release` environment, which the developer can protect with required reviewers.
- **The SBOM is two files** (backend NuGet and frontend npm), each attested against the zip.
- **`actions/attest` for SBOMs**, because `actions/attest-sbom` is deprecated in its favour. Build provenance still uses `actions/attest-build-provenance`.
- **PR titles follow Conventional Commits**, and the ruleset requires the `PR title` check. Dependabot titles get the `build(deps)` prefix.
- **Health shows the version to everyone and the commit only to a signed-in user**, as the story asks.
