#!/usr/bin/env bash
# Release notes from the Conventional Commits subjects between the previous v* tag and <tag> (S2A-5). Squash merges
# make each PR title one commit subject on main. Usage: release-notes.sh <tag> [previous-tag]
set -euo pipefail

TAG="${1:?usage: release-notes.sh <tag> [previous-tag]}"
PREVIOUS="${2:-$(git describe --tags --abbrev=0 --match 'v*' "$TAG^" 2>/dev/null || true)}"
RANGE="${PREVIOUS:+$PREVIOUS..}$TAG"

git log --no-merges --format=%s "$RANGE" | awk '
    function entry(scope, text) { return "- " (scope != "" ? "**" scope "**: " : "") text }
    match($0, /^[a-z]+(\([a-z0-9-]+\))?!?: /) {
        header = substr($0, 1, RLENGTH - 2); text = substr($0, RLENGTH + 1)
        breaking = header ~ /!$/; sub(/!$/, "", header)
        type = header; scope = ""
        if (match(header, /\(.*\)/)) { type = substr(header, 1, RSTART - 1); scope = substr(header, RSTART + 1, RLENGTH - 2) }
        label = scope
        if (breaking) section = "Breaking changes"
        else if (type == "feat") section = "Features"
        else if (type == "fix" || type == "security") section = "Fixes"
        else if (type == "perf") section = "Performance"
        else if (type == "build" && scope == "deps") section = "Dependencies"
        else { section = "Other changes"; label = type (scope != "" ? "/" scope : "") }
        if (section == "Dependencies") label = ""
        items[section] = items[section] entry(label, text) "\n"
        next
    }
    { items["Other changes"] = items["Other changes"] "- " $0 "\n" }
    END {
        n = split("Breaking changes|Features|Fixes|Performance|Dependencies|Other changes", order, "|")
        for (i = 1; i <= n; i++) if (order[i] in items) printf "## %s\n\n%s\n", order[i], items[order[i]]
    }'
[[ -n "$PREVIOUS" ]] && echo "Changes since $PREVIOUS." || echo "First release."
