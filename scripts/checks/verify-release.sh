#!/usr/bin/env bash
# Verify a release before deploying it (S2A-5; S3-3 deploys only what passes): the assets are exactly the expected
# set, match SHA256SUMS, and the zip and SBOMs carry GitHub artifact attestations (Sigstore) made by this repository's
# release workflow from this tag on a GitHub-hosted runner. Then a copy of the zip with one byte flipped must fail.
# Usage: verify-release.sh <tag> [repo]   (needs gh, signed in with read access)
set -euo pipefail

TAG="${1:?usage: verify-release.sh <tag> [owner/repo]}"
REPO="${2:-${GITHUB_REPOSITORY:-tnbozman/crm}}"
SIGNER="$REPO/.github/workflows/release.yml"
DIR=$(mktemp -d)
trap 'rm -rf "$DIR"' EXIT

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

gh release download "$TAG" --repo "$REPO" --dir "$DIR"
cd "$DIR"

ZIP="crm-$TAG.zip"
expected=$(printf '%s\n' "$ZIP" "crm-$TAG-backend.cdx.json" "crm-$TAG-frontend.cdx.json" "crm-$TAG-licences.csv" SHA256SUMS | sort)
actual=$(ls -1 | sort)
[[ "$actual" == "$expected" ]] || fail "release assets differ from the expected set:"$'\n'"$(diff <(echo "$expected") <(echo "$actual"))"

sha256sum --check --strict SHA256SUMS || fail "an asset does not match SHA256SUMS"

verify() { # $1 file, $2 predicate type
    gh attestation verify "$1" --repo "$REPO" --signer-workflow "$SIGNER" --source-ref "refs/tags/$TAG" \
        --deny-self-hosted-runners --predicate-type "$2"
}
verify "$ZIP" https://slsa.dev/provenance/v1 || fail "$ZIP has no valid build-provenance attestation from $SIGNER at $TAG"
# The SBOMs (backend and frontend) are attested against the zip they describe.
verify "$ZIP" https://cyclonedx.org/bom >/dev/null || fail "$ZIP has no valid SBOM attestation from $SIGNER at $TAG"

# Negative control: the same check must reject a modified zip.
cp "$ZIP" tampered.zip
printf '\xff' | dd of=tampered.zip bs=1 seek=100 count=1 conv=notrunc status=none
if verify tampered.zip https://slsa.dev/provenance/v1 >/dev/null 2>&1; then
    fail "a tampered copy of $ZIP verified: the check proves nothing"
else
    echo "verify-release: a tampered copy of $ZIP is rejected, as it must be."
fi

if [[ $ERRORS -eq 0 ]]; then
    echo "verify-release: $TAG from $REPO is attested by $SIGNER and intact."
else
    echo "verify-release: $ERRORS check(s) failed for $TAG." >&2
    exit 1
fi
