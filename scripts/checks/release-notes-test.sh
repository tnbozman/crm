#!/usr/bin/env bash
# Tests for release-notes.sh (S2A-5) on a throwaway git repository. Run via: make lint
set -euo pipefail

SCRIPT="$(cd "$(dirname "$0")/.." && pwd)/release-notes.sh"
REPO=$(mktemp -d)
trap 'rm -rf "$REPO"' EXIT
cd "$REPO"
git init -q -b main && git config user.name test && git config user.email test@example.invalid
c() { git commit -q --allow-empty -m "$1"; }
c "feat: first feature" && git tag v1.0.0
c "feat(directory): add organisation search (#12)"
c "fix(access): reject an expired session (#13)"
c "build(deps): bump vue from 3.5.0 to 3.5.1 (#14)"
git checkout -q -b topic && c "docs: explain the release (#15)" && git checkout -q main
git merge -q --no-ff -m "Merge pull request #15 from someone/branch" topic
c "feat(access)!: drop the v0 sign-in route (#16)"
git tag v1.1.0

notes=$(bash "$SCRIPT" v1.1.0)
ERRORS=0
has() { grep -qF -- "$1" <<<"$notes" || { echo "FAIL: notes lack: $1" >&2; ERRORS=$((ERRORS + 1)); }; }
lacks() { ! grep -qF -- "$1" <<<"$notes" || { echo "FAIL: notes should not contain: $1" >&2; ERRORS=$((ERRORS + 1)); }; }

has "## Breaking changes"
has "- **access**: drop the v0 sign-in route (#16)"
has "## Features"
has "- **directory**: add organisation search (#12)"
has "## Fixes"
has "- **access**: reject an expired session (#13)"
has "## Dependencies"
has "- bump vue from 3.5.0 to 3.5.1 (#14)"
lacks "first feature"
lacks "Merge pull request"
has "## Other changes"
has "- **docs**: explain the release (#15)"

[[ $ERRORS -eq 0 ]] && echo "release-notes-test: all cases passed." || { echo "$notes" >&2; exit 1; }
