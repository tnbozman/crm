.DEFAULT_GOAL := help
SHELL := /bin/bash
SLN := Crm.slnx
WEB := src/web
HOST := src/Crm.Host
OPENAPI := openapi/Crm.Host.json

# dotnet test runs on Microsoft.Testing.Platform (ADR-003). Exit code 8 means "zero tests ran"
# (a filter matched nothing in a project); real failures still exit non-zero.
TEST := dotnet test --solution $(SLN) -p:SkipFrontend=true --ignore-exit-code 8

# The dev database (devcontainer db service). The connection string is built from the devcontainer's CRM_DB_*
# variables and passed in the environment, never on a command line. --reset is refused outside Development.
DEV_DB ?= crm
MIGRATOR = @DOTNET_ENVIRONMENT=Development \
	ConnectionStrings__Crm="Host=$${CRM_DB_HOST:?set by the devcontainer};Database=$(DEV_DB);Username=$${CRM_DB_USER:-postgres};Password=$${CRM_DB_PASSWORD:?set by the devcontainer}" \
	dotnet run --project src/Crm.Migrator -p:SkipFrontend=true --

# Stub for work owned by a later story: $(call todo,<story>,<message>). No commas in the message.
# Prints to stderr and exits 0 so verify and post-create keep working until the story lands.
todo = @echo "TODO($(1)): $(2)" >&2

.PHONY: help doctor setup hooks build build-backend build-web run dev dev-web \
        test test-unit test-int test-arch test-web test-e2e \
        lint lint-workflows format format-check api-client api-client-check \
        db-up db-reset migrate migration-add module-new \
        publish check-dev check-spa check-module-new audit secret-scan sbom check-sbom verify ai-smoke coverage clean \
        event-catalogue scim-sync keycloak-export dast check-github

help:            ## list targets
	@grep -E '^[a-zA-Z0-9_-]+:.*?## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "%-18s %s\n", $$1, $$2}'

doctor:          ## check environment is ready (tools, PostgreSQL, VS Code config)
	@bash scripts/checks/doctor.sh

setup:           ## restore backend and frontend dependencies
	dotnet tool restore && dotnet restore $(SLN)
	cd $(WEB) && pnpm install --frozen-lockfile

hooks:           ## install git hooks
	git config core.hooksPath .githooks

build:           ## backend build; also builds the frontend into Crm.Host/wwwroot
	dotnet build $(SLN) -c Debug

build-backend:   ## backend only (skip frontend build)
	dotnet build $(SLN) -c Debug -p:SkipFrontend=true

build-web:       ## frontend only
	cd $(WEB) && pnpm build

run:             ## run the host serving the built frontend (https://localhost:5001)
	dotnet run --project $(HOST) --launch-profile https

dev:             ## backend watch (https://localhost:5001) + Vite dev server with /api proxy (http://localhost:5173)
	@# dotnet watch reads -p as --project, so SkipFrontend goes in as an environment variable (an MSBuild property).
	@# If either process exits, wait -n returns and the EXIT trap stops the other.
	@trap 'kill 0' INT TERM EXIT; \
	SkipFrontend=true dotnet watch --project $(HOST) --launch-profile https & \
	cd $(WEB) && pnpm dev & \
	wait -n

dev-web:         ## Vite dev server only (http://localhost:5173; the debugger runs the host)
	cd $(WEB) && pnpm dev

test-unit:       ## tests that need no database
	$(TEST) --filter-not-trait "Category=Integration" --filter-not-trait "Category=Architecture"

test-int:        ## tests needing PostgreSQL
	$(TEST) --filter-trait "Category=Integration"

test-arch:       ## architecture tests
	$(TEST) --filter-trait "Category=Architecture"

test-web:        ## Vitest
	cd $(WEB) && pnpm test --run

test-e2e:        ## Playwright journeys against the built host and Keycloak (needs port 5001 free)
	@bash scripts/e2e.sh

test: test-unit test-int test-arch test-web   ## everything except e2e

lint: format-check   ## C# format check, ESLint, Prettier check, vue-tsc
	@bash scripts/checks/pnpm-version.sh
	@bash scripts/checks/make-targets.sh
	@bash scripts/checks/vscode-config.sh
	@$(MAKE) --no-print-directory lint-workflows
	@bash scripts/checks/github-settings.sh --policy-only
	@bash scripts/checks/zap-results-test.sh
	@bash scripts/checks/pr-title-test.sh
	@bash scripts/checks/release-notes-test.sh
	@bash scripts/checks/devcontainer-config.sh
	@bash scripts/checks/keycloak-config.sh
	@bash scripts/checks/module-outbox-drift.sh
	cd $(WEB) && pnpm lint
	cd $(WEB) && pnpm typecheck

lint-workflows:  ## CI configuration rules, actionlint and zizmor over .github (the Workflow lint job)
	@bash scripts/checks/ci-config.sh

format:          ## apply formatting
	dotnet format $(SLN)
	cd $(WEB) && pnpm format

format-check:    ## fail if formatting would change files
	dotnet format $(SLN) --verify-no-changes
	cd $(WEB) && pnpm format:check

api-client:      ## regenerate the OpenAPI document and TypeScript API types
	dotnet build $(HOST) -p:SkipFrontend=true -p:GenerateOpenApi=true
	@jq -e '.paths["/api/v1/health"]' $(OPENAPI) >/dev/null || { echo "api-client: $(OPENAPI) missing or does not describe /api/v1/health" >&2; exit 1; }
	cd $(WEB) && pnpm api:generate

api-client-check: api-client   ## fail if generated client differs from committed
	@git diff --exit-code -- $(OPENAPI) || { echo "api-client-check: $(OPENAPI) is stale; run make api-client and commit it" >&2; exit 1; }
	@git diff --exit-code -- $(WEB)/src/api || { echo "api-client-check: $(WEB)/src/api is stale; run make api-client and commit it" >&2; exit 1; }

db-up:           ## start the dev database service (run on the Docker host)
	@command -v docker >/dev/null || { echo "db-up: docker is not available here. In the devcontainer the db service is started by docker-compose; check it with make doctor." >&2; exit 1; }
	docker compose -f .devcontainer/docker-compose.yml up -d db

db-reset:        ## drop, recreate and migrate the dev database
	$(MIGRATOR) --reset

migrate:         ## apply pending migrations
	$(MIGRATOR)

migration-add:   ## make migration-add module=Directory name=AddOrganisation
	@bash scripts/migration-add.sh "$(module)" "$(name)"

module-new:      ## scaffold a module: make module-new name=Directory
	@bash scripts/new-module.sh "$(name)"

publish:         ## publish the host (includes wwwroot); VERSION=1.2.3 stamps a release version (default 0.0.0-dev)
	dotnet publish $(HOST) -c Release -o artifacts/publish -p:Version=$(or $(VERSION),0.0.0-dev)

check-dev:       ## smoke test make dev (needs ports 5001 and 5173 free; not part of verify)
	@bash scripts/checks/dev-smoke.sh

check-spa:       ## frontend build checks: incremental build, clean publish contains the SPA
	@bash scripts/checks/frontend-incremental.sh
	@bash scripts/checks/publish-contains-spa.sh

check-module-new: ## scaffold a module in a temporary copy: it builds, passes the architecture, format and its own tests, and migrates
	@bash scripts/checks/new-module.sh

audit:           ## fail on High/Critical vulnerabilities (NuGet incl. transitive, npm)
	@bash scripts/checks/dependency-audit.sh

sbom:            ## CycloneDX SBOMs and licence report of what ships: artifacts/sbom/{backend,frontend}.cdx.json, licences.csv
	mkdir -p artifacts/sbom
	dotnet tool run dotnet-CycloneDX $(HOST)/Crm.Host.csproj -o artifacts/sbom -fn backend.cdx.json -F Json
	cd $(WEB) && pnpm sbom --sbom-format cyclonedx --prod > $(CURDIR)/artifacts/sbom/frontend.cdx.json
	@bash scripts/checks/licence-report.sh

secret-scan:     ## gitleaks over the working tree (tracked and untracked, not ignored)
	@bash scripts/checks/secret-scan.sh

check-sbom:      ## produce the SBOMs and check they are valid CycloneDX listing known components
	@bash scripts/checks/sbom.sh

verify: lint secret-scan build test api-client-check audit check-spa check-module-new   ## what CI runs

ai-smoke:        ## calls each configured AI provider once (skipped without keys)
	$(call todo,S2-7,make ai-smoke calls each configured AI provider)

coverage:        ## coverage report (artifacts/coverage/report/index.html)
	rm -rf artifacts/coverage
	$(TEST) --coverage --coverage-output-format cobertura --results-directory $(CURDIR)/artifacts/coverage
	dotnet reportgenerator -reports:"artifacts/coverage/**/*.cobertura.xml" -targetdir:artifacts/coverage/report -reporttypes:"Html;TextSummary"
	@cat artifacts/coverage/report/Summary.txt

clean:           ## remove build output
	dotnet clean $(SLN) && rm -rf artifacts $(HOST)/wwwroot $(WEB)/dist

event-catalogue: ## regenerate docs/observability/event-catalogue.md from [LoggerMessage] declarations
	$(call todo,S2-4,make event-catalogue generates the log event catalogue)

scim-sync:       ## push Keycloak users and groups to the CRM over SCIM
	$(call todo,S2B-6,make scim-sync runs tools/Crm.ScimSync)

keycloak-export: ## save Keycloak realm changes back to .devcontainer/keycloak/crm-realm.json
	@bash scripts/keycloak-export.sh

dast:            ## OWASP ZAP baseline against the published host (full=1: authenticated active API scan); needs Docker
	@bash scripts/dast.sh $(if $(full),--full)

check-github:    ## compare live repository settings with .github/rulesets (needs an admin gh login)
	@bash scripts/checks/github-settings.sh
