#!/usr/bin/env bash
# OpenSSF Scorecard floor (S2A-4): fails when the aggregate score in a Scorecard JSON result is below the floor in
# .github/scorecard-floor. The floor only rises: raise it to each new best score; lowering it needs an ADR.
# Usage: scorecard-threshold.sh <results.json>   (the JSON written by ossf/scorecard-action, results_format: json)
set -euo pipefail

cd "$(dirname "$0")/../.."

RESULTS="${1:?usage: scorecard-threshold.sh <results.json>}"
FLOOR=$(grep -vE '^\s*(#|$)' .github/scorecard-floor | head -1 | tr -d '[:space:]')
SCORE=$(jq -r '.score // empty' "$RESULTS")

[[ "$FLOOR" =~ ^[0-9]+(\.[0-9]+)?$ ]] || { echo "scorecard-threshold: .github/scorecard-floor holds no number" >&2; exit 1; }
[[ "$SCORE" =~ ^[0-9]+(\.[0-9]+)?$ ]] || { echo "scorecard-threshold: $RESULTS has no aggregate score" >&2; exit 1; }

# Checks scored below 10, so the gap is visible in the job log.
jq -r '.checks[]? | select(.score >= 0 and .score < 10) | "  \(.name): \(.score) — \(.reason)"' "$RESULTS"

if awk -v s="$SCORE" -v f="$FLOOR" 'BEGIN { exit !(s < f) }'; then
    echo "scorecard-threshold: score $SCORE is below the floor $FLOOR (.github/scorecard-floor)." >&2
    exit 1
fi
echo "scorecard-threshold: score $SCORE meets the floor $FLOOR."
if awk -v s="$SCORE" -v f="$FLOOR" 'BEGIN { exit !(s > f) }'; then
    echo "scorecard-threshold: the score is above the floor; raise .github/scorecard-floor to $SCORE."
fi
