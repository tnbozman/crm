#!/usr/bin/env bash
# Regression check: pnpm must always run as the version pinned in src/web/package.json ("packageManager").
# Corepack picks the version from the nearest package.json to the *current directory*, so running
# `pnpm --dir src/web` from the repository root fell back to the latest pnpm, which then refused the pin
# (ERR_PNPM_BAD_PM_VERSION) and broke CI from 2026-11-26. Every pnpm call must run from src/web.
set -euo pipefail
cd "$(dirname "$0")/../.."
fail=0

pinned=$(sed -n 's/.*"packageManager": *"pnpm@\([^"]*\)".*/\1/p' src/web/package.json)
[ -n "$pinned" ] || { echo "pnpm-version: no packageManager pin in src/web/package.json"; exit 1; }

# A. No pnpm invocation outside src/web via --dir/-C (Makefile, scripts, devcontainer, workflows).
if grep -rnE 'pnpm +(--dir|-C)\b' Makefile scripts .devcontainer .github 2>/dev/null | grep -v 'scripts/checks/pnpm-version.sh'; then
  echo "pnpm-version: run pnpm from src/web (cd src/web && pnpm ...), not with --dir/-C"; fail=1
fi

# B. The pnpm that src/web resolves is the pinned version (only when corepack is available).
if command -v corepack >/dev/null 2>&1; then
  actual=$(cd src/web && COREPACK_ENABLE_DOWNLOAD_PROMPT=0 pnpm --version 2>/dev/null || true)
  if [ "$actual" != "$pinned" ]; then
    echo "pnpm-version: src/web resolves pnpm '$actual', expected pinned '$pinned' (is corepack enabled?)"; fail=1
  fi
fi

[ $fail -eq 0 ] && echo "pnpm-version: OK (pnpm $pinned)"
exit $fail
