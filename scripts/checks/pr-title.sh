#!/usr/bin/env bash
# A pull request title must be a Conventional Commits header (S2A-5): squash merges use it as the commit subject, and
# scripts/release-notes.sh groups release notes by its type. Usage: pr-title.sh "<title>"
set -euo pipefail

TITLE="${1-}"
TYPES="feat|fix|perf|refactor|docs|test|build|ci|chore|revert|security"

if [[ "$TITLE" =~ ^($TYPES)(\([a-z0-9][a-z0-9-]*\))?!?:\ [^[:space:]].*$ ]]; then
    echo "pr-title: ok."
else
    cat >&2 <<MSG
pr-title: "$TITLE" is not a Conventional Commits title.
Use <type>(<optional scope>): <summary>, for example "feat(directory): add organisation search".
Types: ${TYPES//|/, }. Add ! before the colon for a breaking change.
MSG
    exit 1
fi
