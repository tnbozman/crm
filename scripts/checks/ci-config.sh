#!/usr/bin/env bash
# Checks CI, Dependabot and git hook configuration. Run via: make lint
set -euo pipefail

cd "$(dirname "$0")/../.."

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

CI=.github/workflows/ci.yml
DEPENDABOT=.github/dependabot.yml

# A. CI exists and runs the same gate as developers.
if [[ ! -f "$CI" ]]; then
    fail "$CI is missing"
elif ! grep -qE '^\s+run:\s+make verify\s*$' "$CI"; then
    fail "$CI does not run 'make verify'"
fi

# A2. make verify scans the working tree for secrets (S2A-2).
grep -qE '^verify:[^#]*\bsecret-scan\b' Makefile || fail "Makefile: verify does not depend on secret-scan"

# B. Every action is pinned to a full commit SHA (supply chain: tags can be moved).
shopt -s nullglob
WORKFLOWS=(.github/workflows/*.yml .github/workflows/*.yaml)
for wf in "${WORKFLOWS[@]}"; do
    while IFS= read -r line; do
        ref=$(sed -E 's/^\s*-?\s*uses:\s*([^ #]+).*/\1/' <<<"$line")
        [[ "$ref" == ./* || "$ref" == docker://* ]] && continue
        [[ "$ref" =~ @[0-9a-f]{40}$ ]] || fail "$wf: '$ref' is not pinned to a commit SHA"
    done < <(grep -E '^\s*-?\s*uses:' "$wf" || true)
done

# G. Every workflow's top-level permissions are exactly 'contents: read'; jobs widen only what they need (S2A-2).
for wf in "${WORKFLOWS[@]}"; do
    top=$(awk '/^permissions:/ { inblock = 1; sub(/^permissions:[[:space:]]*/, ""); if ($0 != "") print; next }
               inblock && /^[^[:space:]#]/ { exit }
               inblock && NF && $1 !~ /^#/ { sub(/[[:space:]]*#.*/, ""); sub(/^[[:space:]]+/, ""); print }' "$wf")
    [[ "$top" == "contents: read" ]] || fail "$wf: top-level permissions must be exactly 'contents: read' (found: '${top//$'\n'/, }')"
done

# C. actionlint (installed by scripts/tools/install-actionlint.sh in the devcontainer and CI).
if command -v actionlint >/dev/null; then
    if [[ ${#WORKFLOWS[@]} -gt 0 ]]; then
        actionlint "${WORKFLOWS[@]}" || fail "actionlint reported problems"
    fi
else
    echo "warn: actionlint not installed; run scripts/tools/install-actionlint.sh" >&2
fi

# H. zizmor (installed by scripts/tools/install-zizmor.sh): template injection, excessive permissions, unpinned
#    actions, pull_request_target misuse, Dependabot cooldown. Offline here so make lint is deterministic; the
#    Workflow lint job also runs the online audits. Settings in .github/zizmor.yml.
if command -v zizmor >/dev/null; then
    zizmor --offline --quiet --no-progress . || fail "zizmor reported problems"
elif [[ -n "${CI:-}" ]]; then
    fail "zizmor is not installed in CI; run scripts/tools/install-zizmor.sh"
else
    echo "warn: zizmor not installed; run scripts/tools/install-zizmor.sh" >&2
fi

# I. PR gates (S2A-2). The job names are the required status checks in .github/rulesets/main.json.
DEPREVIEW=.github/workflows/dependency-review.yml
if [[ -f "$DEPREVIEW" ]]; then
    grep -qE '^\s+name: Dependency review\s*$' "$DEPREVIEW" || fail "$DEPREVIEW has no job named 'Dependency review'"
    grep -qE '^\s+-?\s*uses: actions/dependency-review-action@' "$DEPREVIEW" || fail "$DEPREVIEW does not use actions/dependency-review-action"
    grep -qE '^\s+fail-on-severity: high\s*$' "$DEPREVIEW" || fail "$DEPREVIEW must fail on high (and critical) vulnerabilities"
    grep -qE '^\s+comment-summary-in-pr: always\s*$' "$DEPREVIEW" || fail "$DEPREVIEW must comment a summary on the PR"
    # The licence allow-list is .github/licence-allow-list.txt (ADR-019), exactly, in the same order.
    allowed=$(sed -nE 's/^\s+allow-licenses:\s*(.*)$/\1/p' "$DEPREVIEW" | tr -d ' "' )
    expected=$(grep -vE '^\s*(#|$)' .github/licence-allow-list.txt | paste -sd, -)
    [[ "$allowed" == "$expected" ]] \
        || fail "$DEPREVIEW allow-licenses must be .github/licence-allow-list.txt (expected '$expected', found '$allowed')"
else
    fail "$DEPREVIEW is missing"
fi
WFLINT=.github/workflows/workflow-lint.yml
if [[ -f "$WFLINT" ]]; then
    grep -qE '^\s+name: Workflow lint\s*$' "$WFLINT" || fail "$WFLINT has no job named 'Workflow lint'"
    grep -qE '^\s+run: make lint-workflows\s*$' "$WFLINT" || fail "$WFLINT does not run 'make lint-workflows'"
else
    fail "$WFLINT is missing"
fi

# J. The weekly settings drift check (S2A-1) runs make check-github.
SETTINGS=.github/workflows/repo-settings.yml
if [[ -f "$SETTINGS" ]]; then
    grep -qE '^\s+-\s+cron:' "$SETTINGS" || fail "$SETTINGS is not scheduled"
    grep -qE '^\s+make check-github\s*$' "$SETTINGS" || fail "$SETTINGS does not run 'make check-github'"
else
    fail "$SETTINGS is missing"
fi

# K. OpenSSF Scorecard (S2A-4): weekly and on main, SARIF to code scanning, results published, floor enforced.
SCORECARD=.github/workflows/scorecard.yml
if [[ -f "$SCORECARD" ]]; then
    grep -qE '^\s+-\s+cron:' "$SCORECARD" || fail "$SCORECARD is not scheduled"
    grep -qE '^\s+publish_results: true\s*$' "$SCORECARD" || fail "$SCORECARD does not publish results"
    grep -qE 'uses: github/codeql-action/upload-sarif@' "$SCORECARD" || fail "$SCORECARD does not upload SARIF to code scanning"
    grep -qE 'scripts/checks/scorecard-threshold\.sh' "$SCORECARD" || fail "$SCORECARD does not enforce the floor"
else
    fail "$SCORECARD is missing"
fi
grep -qE 'api\.scorecard\.dev/projects/github\.com/tnbozman/crm/badge' README.md || fail "README.md has no Scorecard badge"

# L. DAST (S2A-3): the ZAP baseline on every PR, the authenticated scan weekly; both through make dast.
DAST=.github/workflows/dast.yml
if [[ -f "$DAST" ]]; then
    grep -qE '^\s+pull_request:' "$DAST" || fail "$DAST does not run on pull requests"
    grep -qE '^\s+-\s+cron:' "$DAST" || fail "$DAST has no weekly schedule"
    grep -qE '^\s+run: make dast\s*$' "$DAST" || fail "$DAST does not run 'make dast'"
    grep -qE '^\s+run: make dast full=1\s*$' "$DAST" || fail "$DAST does not run 'make dast full=1'"
    grep -qE '^\s+name: DAST\s*$' "$DAST" || fail "$DAST has no job named 'DAST'"
else
    fail "$DAST is missing"
fi

# M. PR titles are Conventional Commits (S2A-5); Dependabot's titles follow it too.
PRTITLE=.github/workflows/pr-title.yml
if [[ -f "$PRTITLE" ]]; then
    grep -qE '^\s+name: PR title\s*$' "$PRTITLE" || fail "$PRTITLE has no job named 'PR title'"
    grep -qE 'scripts/checks/pr-title\.sh "\$TITLE"' "$PRTITLE" || fail "$PRTITLE does not run pr-title.sh on the title (through an env variable)"
else
    fail "$PRTITLE is missing"
fi
[[ $(grep -cE '^\s+prefix: "?build\(deps\)"?' "$DEPENDABOT") -eq $(grep -cE '^\s+-\s+package-ecosystem:' "$DEPENDABOT") ]] \
    || fail "$DEPENDABOT: every ecosystem needs commit-message prefix build(deps), so its PR titles pass the PR-title check"

# N. Releases (S2A-5): only v* tags; make verify and a stamped make publish; attestations made by one job that alone
#    holds id-token: write and attestations: write.
RELEASE=.github/workflows/release.yml
if [[ -f "$RELEASE" ]]; then
    grep -qE "^\s+tags: \[\"v\*\"\]\s*$" "$RELEASE" || fail "$RELEASE must run only on v* tags"
    grep -qE '^\s+branches:' "$RELEASE" && fail "$RELEASE must not run on branch pushes"
    for step in 'make verify' 'make publish VERSION=' 'make sbom' 'scripts/checks/version-stamp.sh' 'scripts/release-notes.sh'; do
        grep -qF "$step" "$RELEASE" || fail "$RELEASE does not run '$step'"
    done
    grep -qE 'uses: actions/attest-build-provenance@' "$RELEASE" || fail "$RELEASE has no build-provenance attestation"
    grep -qE '^\s+sbom-path:' "$RELEASE" || fail "$RELEASE has no SBOM attestation"
    for permission in 'id-token: write' 'attestations: write'; do
        [[ $(grep -cE "^\s+$permission" "$RELEASE") -eq 1 ]] || fail "$RELEASE must grant '$permission' to exactly one job"
    done
else
    fail "$RELEASE is missing"
fi

# D. Dependabot covers every ecosystem we ship.
for ecosystem in nuget npm github-actions devcontainers; do
    grep -qE "package-ecosystem:\s*\"?$ecosystem\"?" "$DEPENDABOT" 2>/dev/null \
        || fail "$DEPENDABOT has no update entry for '$ecosystem'"
done

# F. CodeQL's job can read its own run (actions: read) and upload results (security-events: write).
#    Without actions: read, analyze fails with "Resource not accessible by integration".
CODEQL=.github/workflows/codeql.yml
if [[ -f "$CODEQL" ]]; then
    for permission in "actions: read" "contents: read" "security-events: write"; do
        grep -qE "^\s+$permission\s*(#.*)?$" "$CODEQL" || fail "$CODEQL does not grant '$permission'"
    done
else
    fail "$CODEQL is missing"
fi

# E. Git hooks: fast checks before commit, full gate before push.
check_hook() {
    local hook=".githooks/$1"; shift
    [[ -x "$hook" ]] || fail "$hook is not executable"
    for target in "$@"; do
        grep -qE "^[^#]*\bmake( -[^ ]+)* $target\b" "$hook" || fail "$hook does not run 'make $target'"
    done
}
check_hook pre-commit lint test-unit
check_hook pre-push verify

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "ci-config: all checks passed."
else
    echo "ci-config: $ERRORS check(s) failed." >&2
    exit 1
fi
