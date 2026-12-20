#!/usr/bin/env bash
# Secret scan of the working tree (S2A-2): every tracked file and every untracked file git does not ignore, as it is
# on disk now, so a secret is caught before it is committed. Run via: make secret-scan (in make verify).
# gitleaks is pinned and checksum-verified by scripts/tools/install-gitleaks.sh; rules and allow-list in .gitleaks.toml.
# Usage: secret-scan.sh [--history] — --history scans every commit instead (the one-off evidence scan).
set -euo pipefail

cd "$(dirname "$0")/../.."

if ! command -v gitleaks >/dev/null; then
    echo "secret-scan: gitleaks is not installed; run scripts/tools/install-gitleaks.sh" >&2
    exit 1
fi

if [[ "${1:-}" == "--history" ]]; then
    exec gitleaks git --config .gitleaks.toml --redact --no-banner --verbose .
fi

# Copy the files git would see into a scratch directory, so ignored build output (node_modules, bin, obj, artifacts)
# is never scanned and paths in findings are repository paths.
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
git ls-files -z --cached --others --exclude-standard \
    | tar --null --files-from=- --ignore-failed-read -cf - 2>/dev/null \
    | tar -xf - -C "$TMP"
cp .gitleaks.toml "$TMP/.gitleaks.toml.scan"

cd "$TMP"
if gitleaks dir --config .gitleaks.toml.scan --redact --no-banner --verbose .; then
    echo "secret-scan: no secrets found in the working tree."
else
    echo "secret-scan: gitleaks found secrets (above). Remove them, and rotate any that were real." >&2
    exit 1
fi
