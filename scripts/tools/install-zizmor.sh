#!/usr/bin/env bash
# Installs a pinned, checksum-verified zizmor (GitHub Actions security linter, S2A-2).
# The binary comes from the PyPI wheel, whose SHA-256 PyPI publishes independently of the download.
# Used by the devcontainer Dockerfile and CI. Usage: install-zizmor.sh [install-dir]
# To bump: change VERSION and both checksums from https://pypi.org/pypi/zizmor/<version>/json (manylinux wheels).
set -euo pipefail

VERSION=1.33.1
DIR="${1:-$HOME/.local/bin}"

case "$(uname -m)" in
    x86_64) WHEEL="zizmor-${VERSION}-py3-none-manylinux_2_28_x86_64.whl"
        SHA256=49eb92a95347e7da58c3123e4d5b297dbb6fe8ecc328e9db68df14c08e25e151 ;;
    aarch64 | arm64) WHEEL="zizmor-${VERSION}-py3-none-manylinux_2_24_aarch64.whl"
        SHA256=0927b0f2f86d67a98444ae7fe2529963e29ffc3acff73e588f479f33361c926c ;;
    *) echo "install-zizmor: unsupported architecture $(uname -m)" >&2; exit 1 ;;
esac

if command -v zizmor >/dev/null && [[ "$(zizmor --version)" == "zizmor $VERSION" ]]; then
    echo "zizmor $VERSION already installed"
    exit 0
fi

TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
curl -fsSL -o "$TMP/$WHEEL" "https://files.pythonhosted.org/packages/py3/z/zizmor/${WHEEL}"
echo "${SHA256}  $TMP/$WHEEL" | sha256sum --check --quiet
# A wheel is a zip; the binary is its only script.
python3 -c 'import sys, zipfile; z = zipfile.ZipFile(sys.argv[1]); open(sys.argv[2], "wb").write(z.read(sys.argv[3]))' \
    "$TMP/$WHEEL" "$TMP/zizmor" "zizmor-${VERSION}.data/scripts/zizmor"
mkdir -p "$DIR"
install -m 0755 "$TMP/zizmor" "$DIR/zizmor"
echo "zizmor $VERSION installed to $DIR"
