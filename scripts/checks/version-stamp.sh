#!/usr/bin/env bash
# The published host carries the release version and commit (S2A-5): Crm.Host.dll's informational version must be
# <version>+<commit>. Usage: version-stamp.sh <publish-dir> <version> <commit-sha>
set -euo pipefail

DIR="${1:?usage: version-stamp.sh <publish-dir> <version> <commit-sha>}"
VERSION="${2:?version}"
SHA="${3:?commit sha}"
DLL="$DIR/Crm.Host.dll"

[[ -f "$DLL" ]] || { echo "version-stamp: $DLL not found" >&2; exit 1; }
# The attribute's value is a UTF-8 string in the assembly's metadata.
if LC_ALL=C grep -aq -- "${VERSION}+${SHA}" "$DLL"; then
    echo "version-stamp: $DLL is ${VERSION}+${SHA}."
else
    found=$(LC_ALL=C grep -aoE '[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?\+[0-9a-f]{7,40}' "$DLL" | head -1 || true)
    echo "version-stamp: $DLL is '${found:-unstamped}', expected ${VERSION}+${SHA}." >&2
    exit 1
fi
