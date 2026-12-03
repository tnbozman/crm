#!/usr/bin/env bash
# S1-4: make module-new scaffolds a compliant module (ADR-013). Runs in a temporary copy of the working tree,
# so the repository is never changed. Run via: make check-module-new (part of make verify).
set -euo pipefail

cd "$(dirname "$0")/../.."
ROOT=$PWD

ERRORS=0
fail() { echo "FAIL: $*" >&2; ERRORS=$((ERRORS + 1)); }
step() { echo "" && echo "== new-module: $*"; }

WORK=$(mktemp -d)
CHECK_DB="crm_module_check_$$"

# The dev PostgreSQL from the devcontainer and CI (CRM_DB_*); the password goes through the environment, not argv.
sql() {
    PGPASSWORD="${CRM_DB_PASSWORD:-}" psql -h "${CRM_DB_HOST:-}" -U "${CRM_DB_USER:-postgres}" -d "${2:-postgres}" \
        -v ON_ERROR_STOP=1 -tAc "$1"
}
cleanup() {
    sql "DROP DATABASE IF EXISTS \"$CHECK_DB\" WITH (FORCE)" \
        >/dev/null 2>&1 || true
    rm -rf "$WORK"
}
trap cleanup EXIT

# Tracked and untracked (not ignored) files, so uncommitted template changes are tested too.
git ls-files -co --exclude-standard \
    | while IFS= read -r f; do [[ -e "$f" ]] && printf '%s\0' "$f"; done \
    | tar --null -T - -cf - | tar -xf - -C "$WORK"
cd "$WORK"

MAKE=(make --no-print-directory)

tree_digest() { find . -path ./node_modules -prune -o -type f -print0 | sort -z | xargs -0 sha1sum | sha1sum; }

step "rejects names that are not PascalCase or already taken"
before=$(tree_digest)
for bad in "" zzz "Zz-z" "1Zzz" "Host" "Mediator" "SharedKernel"; do
    if "${MAKE[@]}" module-new name="$bad" >/dev/null 2>&1; then
        fail "make module-new name='$bad' succeeded; it must be refused"
    fi
done
[[ "$(tree_digest)" == "$before" ]] || fail "a refused name changed files"

step "scaffolds Zzz"
"${MAKE[@]}" module-new name=Zzz || { echo "FAIL: make module-new name=Zzz failed" >&2; exit 1; }

expect_file() { [[ -f "$1" ]] || fail "missing $1"; }
expect_dir() { [[ -d "$1" ]] || fail "missing folder $1"; }

M=src/Modules/Crm.Zzz
expect_file "$M/Crm.Zzz.csproj"
expect_file "$M/ZzzModule.cs"
for folder in Controllers Services Dtos Models Persistence Mapping Validation Handlers Skills Telemetry; do
    expect_dir "$M/$folder"
done
expect_file "$M/Persistence/ZzzDbContext.cs"
compgen -G "$M/Persistence/Migrations/*_Initial.cs" >/dev/null || fail "missing the initial migration in $M/Persistence/Migrations"
expect_dir src/Crm.Mediator/Contracts/Zzz
expect_file tests/Modules/Zzz/Crm.Zzz.Tests/Crm.Zzz.Tests.csproj
expect_dir src/web/src/features/zzz

grep -q 'src/Modules/Crm.Zzz/Crm.Zzz.csproj' Crm.slnx || fail "Crm.slnx does not include the module"
grep -q 'tests/Modules/Zzz/Crm.Zzz.Tests/Crm.Zzz.Tests.csproj' Crm.slnx || fail "Crm.slnx does not include the module's tests"

step "scaffolds Yyy and adds the module exchange fixture (scripts/checks/module-exchange)"
"${MAKE[@]}" module-new name=Yyy >/dev/null || { echo "FAIL: make module-new name=Yyy failed" >&2; exit 1; }
(cd "$ROOT/scripts/checks/module-exchange" && find . -type f ! -name README.md -print0 | tar --null -T - -cf -) | tar -xf -
# Yyy registers the fixture's service and subscriber (fully qualified: no usings to add).
sed -i 's|^\(\s*\)services.AddRequestHandler<GetYyyItemSummaryHandler>();|&\n\1services.AddScoped<Crm.Yyy.Services.IZzzMirrorService, Crm.Yyy.Services.ZzzMirrorService>();\n\1services.AddEventSubscriber<Crm.Yyy.Handlers.ZzzItemCreatedSubscriber>();|' \
    src/Modules/Crm.Yyy/YyyModule.cs
grep -q ZzzItemCreatedSubscriber src/Modules/Crm.Yyy/YyyModule.cs || fail "could not register the exchange subscriber in YyyModule.cs"

step "each module gets its own block of log event IDs, in creation order"
grep -q 'const int FirstEventId = 4000;' src/Modules/Crm.Zzz/Telemetry/ZzzTelemetry.cs || fail "Zzz did not get the event IDs from 4000"
grep -q 'const int FirstEventId = 5000;' src/Modules/Crm.Yyy/Telemetry/YyyTelemetry.cs || fail "Yyy did not get the event IDs from 5000"

step "a second scaffold of the same name is refused"
if "${MAKE[@]}" module-new name=Zzz >/dev/null 2>&1; then
    fail "make module-new name=Zzz succeeded twice"
fi

step "the outbox drift check passes on the generated module and fails on a planted change"
bash scripts/checks/module-outbox-drift.sh || fail "module-outbox-drift.sh fails on a freshly generated module"
RELAY=src/Modules/Crm.Zzz/Persistence/Messaging/ZzzOutboxRelay.cs
cp "$RELAY" "$WORK/relay.orig"
sed -i 's/public const int MaxAttempts = 10;/public const int MaxAttempts = 11;/' "$RELAY"
if bash scripts/checks/module-outbox-drift.sh >/dev/null 2>&1; then
    fail "module-outbox-drift.sh passed with a planted change to $RELAY"
fi
cp "$WORK/relay.orig" "$RELAY"
echo "// extra" >src/Modules/Crm.Zzz/Persistence/Messaging/Extra.cs
if bash scripts/checks/module-outbox-drift.sh >/dev/null 2>&1; then
    fail "module-outbox-drift.sh passed with a file added to the module's Messaging folder"
fi
rm src/Modules/Crm.Zzz/Persistence/Messaging/Extra.cs
rm "$WORK/relay.orig"

step "the solution builds and the architecture tests pass"
dotnet build Crm.slnx -c Debug -p:SkipFrontend=true -nologo -v quiet || fail "dotnet build failed"
"${MAKE[@]}" test-arch || fail "make test-arch failed"

step "the generated code is formatted (make lint)"
dotnet format Crm.slnx --verify-no-changes --include src/Modules/Crm.Zzz/ tests/Modules/Zzz/ src/Crm.Mediator/Contracts/Zzz/ \
    || fail "generated C# is not formatted; fix the templates in scripts/templates/module"
(cd "$ROOT/src/web" && node_modules/.bin/prettier --check "$WORK/src/web/src/features/zzz") \
    || fail "the generated web feature folder is not formatted"

step "the generated module's own tests pass (unit, and integration against PostgreSQL)"
dotnet test --project tests/Modules/Zzz/Crm.Zzz.Tests -p:SkipFrontend=true || fail "the generated Crm.Zzz.Tests failed"

step "make db-reset and make migrate apply the module's migrations through the Migrator"
[[ -n "${CRM_DB_HOST:-}" && -n "${CRM_DB_PASSWORD:-}" ]] || fail "CRM_DB_HOST and CRM_DB_PASSWORD are not set (the devcontainer and CI set them)"
reset_output=$("${MAKE[@]}" db-reset DEV_DB="$CHECK_DB" 2>&1) || fail "make db-reset failed"
echo "$reset_output"
grep -qE "migrated (.*, )?Zzz(,|$)" <<<"$reset_output" || fail "make db-reset did not migrate Zzz"
[[ "$(sql "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'zzz' AND table_name = 'Items'" "$CHECK_DB")" == 1 ]] \
    || fail "zzz.Items does not exist after make db-reset"
"${MAKE[@]}" migrate DEV_DB="$CHECK_DB" || fail "make migrate on an up-to-date database failed"

step "Zzz and Yyy exchange an event and a query through the mediator (API-level, real PostgreSQL)"
ConnectionStrings__Crm="Host=${CRM_DB_HOST:-};Database=$CHECK_DB;Username=${CRM_DB_USER:-postgres};Password=${CRM_DB_PASSWORD:-}" \
    dotnet test --project tests/Crm.Host.Tests -p:SkipFrontend=true --filter-class Crm.Host.Tests.ModuleExchangeTests \
    || fail "the module exchange test failed"

echo ""
if [[ $ERRORS -eq 0 ]]; then
    echo "new-module: all checks passed."
else
    echo "new-module: $ERRORS check(s) failed." >&2
    exit 1
fi
