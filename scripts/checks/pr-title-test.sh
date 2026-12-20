#!/usr/bin/env bash
# Tests for pr-title.sh (S2A-5). Run via: make lint
set -euo pipefail

cd "$(dirname "$0")"
ERRORS=0
expect() { # $1 expected exit code, $2 title
    local code=0
    bash pr-title.sh "$2" >/dev/null 2>&1 || code=$?
    [[ $code -eq $1 ]] || { echo "FAIL: '$2': expected exit $1, got $code" >&2; ERRORS=$((ERRORS + 1)); }
}

expect 0 "feat(directory): add organisation search"
expect 0 "fix: reject an expired session"
expect 0 "build(deps): bump the aspnetcore group with 5 updates"
expect 0 "feat(access)!: drop the v0 sign-in route"
expect 0 "ci(release): attest the SBOM (S2A-5)"
expect 1 "Add organisation search"
expect 1 "feature(directory): add organisation search"
expect 1 "fix(Directory): capital scope"
expect 1 "fix:missing space"
expect 1 "fix: "

[[ $ERRORS -eq 0 ]] && echo "pr-title-test: all cases passed." || exit 1
