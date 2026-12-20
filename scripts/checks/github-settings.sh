#!/usr/bin/env bash
# Repository governance as code (S2A-1). Two parts:
#   1. Policy: the ruleset files in .github/rulesets/ say what the sprint requires (no network; in make lint).
#   2. Drift: the live repository matches those files and has its security and Actions settings on
#      (gh api; make check-github and the weekly repo-settings.yml). Needs a token that can read the repository's
#      administration settings: an admin's gh login locally, the REPO_SETTINGS_TOKEN secret in the workflow.
# Usage: github-settings.sh [--policy-only]
set -euo pipefail

cd "$(dirname "$0")/../.."

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }

MAIN=.github/rulesets/main.json
TAGS=.github/rulesets/tags.json
REQUIRED_CHECKS='["DAST","Dependency review","PR title","Workflow lint","analyze (csharp)","analyze (javascript-typescript)","verify"]'

rule() { jq -c --arg t "$2" '.rules[] | select(.type == $t)' "$1"; }

# ---- 1. Policy -----------------------------------------------------------------------------------------------
if [[ -f "$MAIN" ]]; then
    jq -e '.target == "branch" and .enforcement == "active" and .conditions.ref_name.include == ["~DEFAULT_BRANCH"]' "$MAIN" >/dev/null \
        || fail "$MAIN must be an active branch ruleset on the default branch"
    for type in deletion non_fast_forward required_linear_history pull_request required_status_checks code_scanning; do
        [[ -n "$(rule "$MAIN" "$type")" ]] || fail "$MAIN has no '$type' rule"
    done
    pr=$(rule "$MAIN" pull_request)
    if [[ -n "$pr" ]]; then
        jq -e '.parameters | .required_approving_review_count >= 1 and .require_code_owner_review and
               .dismiss_stale_reviews_on_push and .required_review_thread_resolution' <<<"$pr" >/dev/null \
            || fail "$MAIN pull_request rule must require 1+ approval, code owners, stale dismissal and resolved threads"
    fi
    checks=$(rule "$MAIN" required_status_checks | jq -c '[.parameters.required_status_checks[]?.context] | sort')
    [[ "$checks" == "$REQUIRED_CHECKS" ]] || fail "$MAIN required checks must be $REQUIRED_CHECKS (found ${checks:-none})"
    rule "$MAIN" code_scanning | jq -e '.parameters.code_scanning_tools | any(.tool == "CodeQL")' >/dev/null 2>&1 \
        || fail "$MAIN code_scanning rule must require CodeQL results"
    # Bypass: nobody, or only the admin role (the break-glass maintainer), and only through a pull request.
    jq -e '(.bypass_actors // []) | all(.actor_type == "RepositoryRole" and .actor_id == 5 and .bypass_mode == "pull_request")' "$MAIN" >/dev/null \
        || fail "$MAIN bypass list may name only the admin role, in pull_request mode"
else
    fail "$MAIN is missing"
fi

if [[ -f "$TAGS" ]]; then
    jq -e '.target == "tag" and .enforcement == "active" and .conditions.ref_name.include == ["refs/tags/v*"]' "$TAGS" >/dev/null \
        || fail "$TAGS must be an active tag ruleset on refs/tags/v*"
    for type in creation update deletion; do
        [[ -n "$(rule "$TAGS" "$type")" ]] || fail "$TAGS has no '$type' rule"
    done
    jq -e '(.bypass_actors // []) | all(.actor_type == "RepositoryRole" and .actor_id == 5)' "$TAGS" >/dev/null \
        || fail "$TAGS bypass list may name only the admin role (maintainers cut release tags)"
else
    fail "$TAGS is missing"
fi

# Community and review files (S2A-1).
CODEOWNERS=.github/CODEOWNERS
if [[ -f "$CODEOWNERS" ]]; then
    for path in /.github/ /infra/ /src/Modules/Crm.Access/ /src/Crm.SharedKernel/Security/ /docs/compliance-matrix.md; do
        grep -qE "^${path//./\\.}\s+@" "$CODEOWNERS" || fail "$CODEOWNERS does not assign an owner to $path"
    done
else
    fail "$CODEOWNERS is missing"
fi
[[ -f SECURITY.md ]] && grep -qi "security/advisories/new" SECURITY.md \
    || fail "SECURITY.md is missing or does not point to private vulnerability reporting"
[[ -f CONTRIBUTING.md ]] && grep -q "make verify" CONTRIBUTING.md && grep -q "Signed-off-by" CONTRIBUTING.md \
    || fail "CONTRIBUTING.md is missing or does not cover make verify and DCO sign-off"
[[ -f .github/pull_request_template.md ]] && grep -qi "security" .github/pull_request_template.md \
    || fail ".github/pull_request_template.md is missing or has no security checklist"
for template in bug_report.yml feature_request.yml config.yml; do
    [[ -f ".github/ISSUE_TEMPLATE/$template" ]] || fail ".github/ISSUE_TEMPLATE/$template is missing"
done

if [[ "${1:-}" == "--policy-only" ]]; then
    [[ $ERRORS -eq 0 ]] && { echo "github-settings: ruleset files meet the policy."; exit 0; }
    echo "github-settings: $ERRORS policy check(s) failed." >&2; exit 1
fi

# ---- 2. Drift against the live repository ----------------------------------------------------------------------
REPO="${GITHUB_REPOSITORY:-$(git remote get-url origin | sed -E 's#^(https://github.com/|git@github.com:)##; s#\.git$##; s#^.*/git/##')}"
api() { gh api -H "Accept: application/vnd.github+json" "$@"; }

# The fields a ruleset file states; the live ruleset may add defaults, which are ignored.
normalise() {
    jq -S '{name, target, enforcement, conditions,
            bypass_actors: ((.bypass_actors // []) | map({actor_id, actor_type, bypass_mode}) | sort_by(.actor_id)),
            rules: (.rules | sort_by(.type))}'
}
# Keep only the parameters the file sets, so live defaults do not count as drift.
project() { # $1 file JSON, stdin live JSON
    jq -S --argjson want "$1" '
        def pick($w): if ($w | type) == "object" then with_entries(select(.key as $k | $w | has($k)) | .key as $k | .value |= pick($w[$k]))
                      else . end;
        .rules |= map(. as $r | ($want.rules[] | select(.type == $r.type) | .parameters) as $p
                      | if $p == null then {type} else {type, parameters: ($r.parameters | pick($p))} end)
        | (.rules[]?.parameters.required_status_checks? // empty) |= sort_by(.context)'
}

for file in .github/rulesets/*.json; do
    name=$(jq -r .name "$file")
    id=$(api "repos/$REPO/rulesets" --jq ".[] | select(.name == \"$name\") | .id" 2>/dev/null || true)
    if [[ -z "$id" ]]; then
        fail "ruleset '$name' ($file) does not exist on $REPO"
        continue
    fi
    want=$(normalise <"$file")
    want=$(jq -S '(.rules[]?.parameters.required_status_checks? // empty) |= sort_by(.context)' <<<"$want")
    live=$(api "repos/$REPO/rulesets/$id" | normalise | project "$want")
    if [[ "$want" != "$live" ]]; then
        fail "ruleset '$name' on $REPO differs from $file (< file, > live):"
        lines() { jq -c 'del(.rules), .rules[]'; }
        diff <(lines <<<"$want") <(lines <<<"$live") | grep -E '^[<>]' | sed 's/^/    /' >&2 || true
    fi
done

security=$(api "repos/$REPO" --jq .security_and_analysis 2>/dev/null || echo null)
for feature in secret_scanning secret_scanning_push_protection dependabot_security_updates; do
    [[ "$(jq -r ".$feature.status // \"unknown\"" <<<"$security")" == "enabled" ]] || fail "$feature is not enabled on $REPO"
done
[[ "$(api "repos/$REPO/private-vulnerability-reporting" --jq .enabled 2>/dev/null)" == "true" ]] \
    || fail "private vulnerability reporting is not enabled on $REPO (or the token cannot read it)"
api "repos/$REPO/vulnerability-alerts" >/dev/null 2>&1 || fail "Dependabot alerts are not enabled on $REPO (or the token cannot read them)"

workflow=$(api "repos/$REPO/actions/permissions/workflow" 2>/dev/null || echo '{}')
[[ "$(jq -r '.default_workflow_permissions // "unknown"' <<<"$workflow")" == "read" ]] \
    || fail "Actions default GITHUB_TOKEN permission is not read-only on $REPO (or the token cannot read it)"
[[ "$(jq -r '.can_approve_pull_request_reviews // "unknown"' <<<"$workflow")" == "false" ]] \
    || fail "Actions may approve pull requests on $REPO (or the token cannot read it)"
[[ "$(api "repos/$REPO/actions/permissions" --jq '.sha_pinning_required // "unknown"' 2>/dev/null)" == "true" ]] \
    || fail "Actions policy does not require SHA-pinned actions on $REPO (or the token cannot read it)"
[[ "$(api "repos/$REPO/actions/permissions/fork-pr-contributor-approval" --jq .approval_policy 2>/dev/null)" == "all_external_contributors" ]] \
    || fail "workflows from forks do not need approval for all outside contributors on $REPO (or the token cannot read it)"

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "github-settings: $REPO matches .github/rulesets and the security settings."
else
    echo "github-settings: $ERRORS check(s) failed for $REPO." >&2
    exit 1
fi
