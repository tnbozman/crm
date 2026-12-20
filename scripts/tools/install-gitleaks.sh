#!/usr/bin/env bash
# Installs a pinned, checksum-verified gitleaks (secret scanner, S2A-2).
# Used by the devcontainer Dockerfile and CI. Usage: install-gitleaks.sh [install-dir]
# To bump: change VERSION and both checksums from the release's gitleaks_<version>_checksums.txt.
set -euo pipefail

VERSION=8.30.1
DIR="${1:-$HOME/.local/bin}"

case "$(uname -m)" in
    x86_64) ARCH=x64; SHA256=551f6fc83ea457d62a0d98237cbad105af8d557003051f41f3e7ca7b3f2470eb ;;
    aarch64 | arm64) ARCH=arm64; SHA256=e4a487ee7ccd7d3a7f7ec08657610aa3606637dab924210b3aee62570fb4b080 ;;
    *) echo "install-gitleaks: unsupported architecture $(uname -m)" >&2; exit 1 ;;
esac

if command -v gitleaks >/dev/null && [[ "$(gitleaks version)" == "$VERSION" ]]; then
    echo "gitleaks $VERSION already installed"
    exit 0
fi

TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
ARCHIVE="gitleaks_${VERSION}_linux_${ARCH}.tar.gz"
curl -fsSL -o "$TMP/$ARCHIVE" "https://github.com/gitleaks/gitleaks/releases/download/v${VERSION}/${ARCHIVE}"
echo "${SHA256}  $TMP/$ARCHIVE" | sha256sum --check --quiet
tar -xzf "$TMP/$ARCHIVE" -C "$TMP" gitleaks
mkdir -p "$DIR"
install -m 0755 "$TMP/gitleaks" "$DIR/gitleaks"
echo "gitleaks $VERSION installed to $DIR"
