#!/usr/bin/env bash
# Asserts the Makefile exposes the targets promised in CLAUDE.md.
# Run via: make lint (and CI through make verify).
set -euo pipefail

cd "$(dirname "$0")/../.."

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

HELP_TARGETS=$(make --no-print-directory -s help | awk '{print $1}' | sort -u)

has_target() { grep -qx "$1" <<<"$HELP_TARGETS"; }

# A. Every target in the CLAUDE.md "Commands" block appears in make help.
CLAUDE_TARGETS=$(awk '/^## Commands/,/^## Test-driven/' CLAUDE.md | grep -oE '^make [a-z-]+' | awk '{print $2}' | sort -u)
for t in $CLAUDE_TARGETS; do
    has_target "$t" || fail "CLAUDE.md lists 'make $t' but make help does not"
done

# B. Every target in the Makefile spec (docs/environment.md §3, the .PHONY list) appears in make help.
# The awk reads to the end rather than exiting early: an early exit makes the writer fail with SIGPIPE under pipefail.
SPEC_TARGETS=$(awk '/^## 3\. Makefile/,/^## 4\./' docs/environment.md \
    | awk 'done{next} /^\.PHONY:/{on=1} on{print} on && !/\\$/{done=1}' \
    | sed -e 's/^\.PHONY://' -e 's/\\//g' | tr -s ' \t' '\n' | grep -v '^$' | sort -u)
[[ -n "$SPEC_TARGETS" ]] || fail "could not read the .PHONY list from docs/environment.md §3"
for t in $SPEC_TARGETS; do
    has_target "$t" || fail "docs/environment.md §3 specifies '$t' but make help does not list it"
done

# C. Every stub names the story that will implement it: $(call todo,S<sprint>-<n>,<message>).\n#    Sprint IDs may carry a letter (S2A, S2B) and story IDs a split suffix (S1-6a).
while IFS= read -r line; do
    [[ "$line" =~ \$\(call\ todo,S[0-9]+[A-Z]?-[0-9]+[a-z]?,[^,]+\)$ ]] || fail "stub without a story ID or message: $line"
done < <(grep -n 'call todo' Makefile | grep -v '^[0-9]*:#')

# D. No stub outlives its story: a stub must not name a story that is ticked in its sprint file.
for story in $(grep -oE 'call todo,S[0-9]+[A-Z]?-[0-9]+[a-z]?' Makefile | cut -d, -f2 | sort -u); do
    num=$(sed -E 's/^S([0-9]+)([A-Z]?)-.*/\1/' <<<"$story")
    letter=$(sed -E 's/^S([0-9]+)([A-Z]?)-.*/\2/' <<<"$story" | tr 'A-Z' 'a-z')
    sprint=$(printf 's%02d%s' "$num" "$letter")
    if grep -qE "^### ✅ ${story} " docs/sprints/${sprint}-*.md 2>/dev/null; then
        fail "Makefile still stubs $story, but $story is ticked in docs/sprints/${sprint}-*.md"
    fi
done

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "make-targets: all checks passed."
else
    echo "make-targets: $ERRORS check(s) failed." >&2
    exit 1
fi
