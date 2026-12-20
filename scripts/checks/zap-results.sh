#!/usr/bin/env bash
# ZAP result policy (S2A-3): fails on any High alert, and on any Medium alert whose rule is not accepted in
# .zap/rules.tsv with a reason. Low and informational alerts are reported only.
# .zap/rules.tsv lines: <plugin id> TAB IGNORE|WARN|FAIL TAB <reason>. A Medium is accepted only by IGNORE or WARN
# with a non-empty reason. ZAP reads the same file (-c) for the scan itself.
# Usage: zap-results.sh <zap-report.json> [rules.tsv]
set -euo pipefail

REPORT="${1:?usage: zap-results.sh <zap-report.json> [rules.tsv]}"
RULES="${2:-$(dirname "$0")/../../.zap/rules.tsv}"

# Accepted plugin IDs: IGNORE or WARN with a reason.
ACCEPTED=$({ grep -vE '^\s*(#|$)' "$RULES" || true; } | awk -F'\t' '($2 == "IGNORE" || $2 == "WARN") && $3 ~ /[^[:space:]]/ { print $1 }' \
    | jq -R . | jq -sc .)

summary=$(jq -r --argjson accepted "$ACCEPTED" '
    [.site[]?.alerts[]? | {id: .pluginid, name: .alert, risk: (.riskcode | tonumber), count: (.count // "?")}]
    | unique_by(.id) | sort_by(-.risk, .id)[]
    | .id as $id
    | (if .risk == 3 then "FAIL"
       elif .risk == 2 then (if ($accepted | index($id)) then "accepted" else "FAIL" end)
       else "info" end) as $verdict
    | "\($verdict)\t\(["Info","Low","Medium","High"][.risk])\t\(.id)\t\(.name) (\(.count))"' "$REPORT")

if [[ -n "$summary" ]]; then
    awk -F'\t' '{ printf "%-9s %-7s %-6s %s\n", $1, $2, $3, $4 }' <<<"$summary"
fi
failures=$(grep -c '^FAIL' <<<"$summary" || true)
if [[ "$failures" -gt 0 ]]; then
    echo "zap-results: $failures alert(s) fail the policy: every High, and every Medium not accepted with a reason in .zap/rules.tsv." >&2
    exit 1
fi
echo "zap-results: no High alerts and no unaccepted Medium alerts."
