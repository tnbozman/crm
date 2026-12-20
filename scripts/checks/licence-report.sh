#!/usr/bin/env bash
# Licence report of what ships (S2A-2): reads the CycloneDX SBOMs made by make sbom and writes
# artifacts/sbom/licences.csv (ecosystem,name,version,licence). Fails when a component has no licence or one outside
# .github/licence-allow-list.txt. An SPDX expression passes when one OR-alternative has only allowed licences.
set -euo pipefail

cd "$(dirname "$0")/../.."

SBOM=artifacts/sbom
REPORT=$SBOM/licences.csv
ALLOWED=$(grep -vE '^\s*(#|$)' .github/licence-allow-list.txt | jq -R . | jq -sc .)

rows() { # $1 ecosystem, $2 SBOM file
    jq -r --arg eco "$1" '.components[]?
        | [$eco, .name, .version,
           ([.licenses[]? | .license.id // .license.name // .expression] | map(select(. != null)) | join(" AND "))]
        | @csv' "$2" | tr -d '"'
}

{
    echo "ecosystem,name,version,licence"
    rows nuget "$SBOM/backend.cdx.json" | sort -u
    rows npm "$SBOM/frontend.cdx.json" | sort -u
} > "$REPORT"

# A component passes when its licence expression, split on OR, has an alternative whose AND-parts are all allowed.
violations=$(tail -n +2 "$REPORT" | jq -R -r --argjson allowed "$ALLOWED" '
    split(",") as [$eco, $name, $version, $licence]
    | ($licence | gsub("[()]"; "") | split(" OR ")
        | map(split(" AND ") | map(gsub("^\\s+|\\s+$"; "")) | all(. as $l | $allowed | index($l))) | any) as $ok
    | select(($licence == "") or ($ok | not))
    | "\($eco) \($name) \($version): \(if $licence == "" then "no licence in the SBOM" else $licence end)"')

if [[ -n "$violations" ]]; then
    echo "licence-report: components outside the allow-list (.github/licence-allow-list.txt, ADR-019):" >&2
    echo "$violations" >&2
    exit 1
fi
echo "licence-report: $(($(wc -l <"$REPORT") - 1)) components, all licences allowed ($REPORT)."
