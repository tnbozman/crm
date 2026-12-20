#!/usr/bin/env bash
# Tests for zap-results.sh (S2A-3) on synthetic ZAP reports. Run via: make lint
set -euo pipefail

cd "$(dirname "$0")"
DATA=testdata/zap
ERRORS=0

expect() { # $1 expected exit code, $2 report, $3 rules, $4 description
    local code=0
    bash zap-results.sh "$DATA/$2" "$DATA/$3" >/dev/null 2>&1 || code=$?
    if [[ $code -ne $1 ]]; then
        echo "FAIL: $4: expected exit $1, got $code" >&2
        ERRORS=$((ERRORS + 1))
    fi
}

expect 1 high-and-medium.json accepts-10038.tsv "a High alert fails even when the Medium is accepted"
expect 1 medium-only.json none.tsv "a Medium alert not in rules.tsv fails"
expect 1 medium-only.json no-reason.tsv "a Medium alert accepted without a reason fails"
expect 0 medium-only.json accepts-10038.tsv "a Medium alert accepted with a reason passes; Low alerts pass"

[[ $ERRORS -eq 0 ]] && echo "zap-results-test: all cases passed." || exit 1
