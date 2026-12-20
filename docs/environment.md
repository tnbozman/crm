# Environment specification

Reference files for Sprint 0. Claude creates these in the repo, makes them work, and then treats them as the source of truth. Anything marked **verify** must be confirmed against current docs in S0 (do not trust version numbers written here).

## 1. Repository root files

```
.devcontainer/devcontainer.json
.devcontainer/Dockerfile
.devcontainer/docker-compose.yml
.devcontainer/post-create.sh
.vscode/{extensions,settings,launch,tasks}.json
.config/dotnet-tools.json          dotnet-ef, reportgenerator
.editorconfig
.gitattributes
.gitignore
global.json                        pin .NET 10 SDK, rollForward latestFeature
nuget.config
Directory.Build.props              nullable, warnings as errors, analyzers, deterministic
Directory.Packages.props           central package management
Crm.slnx
Makefile
```

## 2. Devcontainer

The container is deliberately "fat": everything is baked in so a fresh clone is productive offline after the first build.

`.devcontainer/devcontainer.json`

```json
{
  "name": "crm",
  "dockerComposeFile": "docker-compose.yml",
  "service": "app",
  "workspaceFolder": "/workspaces/${localWorkspaceFolderBasename}",
  "features": {
    "ghcr.io/devcontainers/features/node:1": { "version": "22" },
    "ghcr.io/devcontainers/features/github-cli:1": {},
    "ghcr.io/devcontainers/features/azure-cli:1": {}
  },
  "forwardPorts": [5000, 5001, 5173, "db:5432", 8025],
  "remoteEnv": {
    "CRM_DB_HOST": "db",
    "ANTHROPIC_API_KEY": "${localEnv:ANTHROPIC_API_KEY}",
    "OPENAI_API_KEY": "${localEnv:OPENAI_API_KEY}"
  },
  "postCreateCommand": "bash .devcontainer/post-create.sh",
  "customizations": {
    "vscode": {
      "extensions": [
        "ms-dotnettools.csdevkit",
        "ms-dotnettools.csharp",
        "ms-ossdata.vscode-pgsql",
        "Vue.volar",
        "dbaeumer.vscode-eslint",
        "esbenp.prettier-vscode",
        "bradlc.vscode-tailwindcss",
        "vitest.explorer",
        "ms-playwright.playwright",
        "editorconfig.editorconfig",
        "ms-vscode.makefile-tools",
        "ms-azuretools.vscode-bicep",
        "redhat.vscode-yaml",
        "GitHub.vscode-github-actions",
        "Anthropic.claude-code"
      ]
    }
  }
}
```

**verify**: the Claude Code extension ID, and that the `node` feature installs corepack so `pnpm` works.

`.devcontainer/Dockerfile`

```dockerfile
FROM mcr.microsoft.com/devcontainers/dotnet:10.0

# OS tools: make, jq, unzip, psql (postgresql-client), browsers for Playwright, fonts
RUN apt-get update && export DEBIAN_FRONTEND=noninteractive \
    && apt-get install -y --no-install-recommends make jq unzip postgresql-client \
    && rm -rf /var/lib/apt/lists/*

# Warm the NuGet cache so the first restore is offline-fast.
# S0: copy Directory.Packages.props and a warm-up project that references every package the plan needs
# (EF Core, Npgsql provider, Identity, OpenIdConnect and JwtBearer handlers, the ADR-017 SAML library, OpenTelemetry, Microsoft.Extensions.AI,
# Microsoft.Agents.AI, Microsoft.Agents.AI.OpenAI, Microsoft.Agents.AI.Anthropic, Anthropic,
# xunit.v3, Shouldly, NSubstitute, Respawn, NetArchTest.Rules, Bogus, Mvc.Testing).
# Playwright: install Chromium with OS dependencies after the frontend is scaffolded.
```

**verify**: image tag `mcr.microsoft.com/devcontainers/dotnet:10.0` exists (listed in the devcontainers image README); package list matches what S0 chooses.

`.devcontainer/docker-compose.yml`

```yaml
services:
  app:
    build:
      context: ..
      dockerfile: .devcontainer/Dockerfile
    volumes:
      - ..:/workspaces/crm:cached
    command: sleep infinity
    depends_on:
      db:
        condition: service_healthy
  db:
    image: postgres:18
    environment:
      POSTGRES_PASSWORD: *dev-db-password   # development container only
    # no ports: see the note below
    volumes:
      - pgdata:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres -h localhost"]
      interval: 10s
      timeout: 5s
      retries: 10
volumes:
  pgdata:
```

> **Changed in S0-10 (repository made public):** the `db` service publishes **no ports**. The development password is public, so the database is reachable only inside the compose network (`db`) and through VS Code forwarding (`"db:5432"`, localhost-only on the developer's machine). The password is defined once with a YAML anchor and passed to the app container as `CRM_DB_PASSWORD` (S0-9). **Changed December 2026:** the `db` service is PostgreSQL 18 instead of SQL Server (ADR-020). `scripts/checks/devcontainer-config.sh` (in `make lint`) enforces this.

Notes: the `workspaces/crm` path must match `workspaceFolder`; the `postgres` password is for the local container only and never used in Azure (Entra authentication there); S11 adds a `mailpit` service (ports 1025, 8025).

`.devcontainer/post-create.sh` must: `dotnet tool restore`, `corepack enable`, `pnpm install` in `src/web`, `make hooks`, wait for the database, run `make db-reset`, print `make help`. It must be idempotent.

## 2a. Identity and telemetry services (added December 2026, S1-6a and S2-4)

Two more compose services, following the same rule as `db`: **no published ports**, reached from the app container by service name and from the developer's browser through VS Code port forwarding (localhost only). Pin exact image versions after querying the registry; the values below are examples.

```yaml
  keycloak:                                        # as built in S1-6a (.devcontainer/docker-compose.yml)
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: admin
      KC_BOOTSTRAP_ADMIN_PASSWORD: *dev-keycloak-password   # development only, public
      KC_HEALTH_ENABLED: "true"
      KC_HOSTNAME: http://localhost:8080
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
    volumes:
      - ./keycloak:/opt/keycloak/data/import:ro
    healthcheck: # bash /dev/tcp GET of http://127.0.0.1:9000/health/ready, expecting "UP" (the image has no curl)

  otel:
    image: mcr.microsoft.com/dotnet/aspire-dashboard:<tag>   # pin the current tag after checking the registry
    environment:
      ASPIRE_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS: "true"  # dev only; UI forwarded to localhost
```

- `devcontainer.json` forwards `keycloak:8080` and `otel:18888` and sets `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel:18889` for the app container.
- `.devcontainer/keycloak/crm-realm.json` is the realm as code: OIDC client `crm-web`, SAML client `crm-saml`, service accounts `crm-scim-sync` and `crm-integration-test`, realm roles matching `Roles`, the SCIM Realm API toggle on, and synthetic personas. `make keycloak-export` writes realm changes back to it.
- Host configuration for Development (`src/Crm.Host/appsettings.Development.json`, published development values only): `Auth:IdentityProviders` with the `keycloak-oidc` entry (S1-6b: authority `http://localhost:8080/realms/crm`, `MetadataAddress` on `http://keycloak:8080`, client `crm-web`, mapper `Keycloak`); `keycloak-saml` follows in S2B. Each OIDC provider's callback is `/signin-oidc/{name}`, so `crm-web` allows exactly `https://localhost:5001/signin-oidc/keycloak-oidc`. Production configuration names only Entra.
- `make doctor` checks both services are healthy and the OIDC discovery document is reachable.

**Keycloak issuer and hostnames (verified in S1-6a with Keycloak 26.8.2).** `KC_HOSTNAME=http://localhost:8080` fixes the issuer and every browser-facing endpoint to the URL the developer's browser uses through VS Code forwarding. `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true` makes requests that arrive as `http://keycloak:8080` (the app container's back channel, `CRM_KEYCLOAK_URL`) get back-channel endpoints on that host. Discovery fetched from the app container therefore returns:

| Field | Value |
| --- | --- |
| `issuer` | `http://localhost:8080/realms/crm` |
| `authorization_endpoint`, `end_session_endpoint` | `http://localhost:8080/realms/crm/protocol/openid-connect/...` (browser) |
| `token_endpoint`, `jwks_uri` | `http://keycloak:8080/realms/crm/protocol/openid-connect/...` (back channel) |

So the host validates tokens against the issuer the browser saw, and never needs `localhost:8080` to resolve inside the app container. `scripts/checks/keycloak-signin.sh` (run by `make doctor`) signs in every persona through `crm-web` with the authorization code flow and PKCE from the app container, and checks the token issuer and `roles` claim; it also proves a wrong password and a request without PKCE are refused.

**Development values (public, never reused):** Keycloak admin `admin` / `Dev_Only_Keycloak_Passw0rd!` (compose anchor, `CRM_KEYCLOAK_ADMIN_PASSWORD` in the app container); personas `admin`, `auditor`, `delivery`, `finance`, `readonly`, `sales` with password `Dev_Only_Persona_Passw0rd!` and `<name>@crm.example` emails; `crm-web` client secret `crm-web-dev-secret-not-for-production`. `scripts/checks/keycloak-config.sh` (in `make lint`) fails on any other secret, email domain, user or private key in the realm file.

**Dev login (S1-7).** `make dev` runs the host with the `https` launch profile, which sets `Auth__DevLogin__Enabled=true`. Then `POST https://localhost:5001/api/v1/access/dev-sign-in/<persona>` (`admin`, `auditor`, `delivery`, `finance`, `readonly`, `sales`) starts a session as that persona without Keycloak. The route does not exist when the flag is off, and the host refuses to start with the flag on outside Development.

**`make keycloak-export`** reads the realm through the admin API's partial export and rewrites `crm-realm.json`, keeping only the realm settings the file already names, realm roles, `crm-*` clients (secret reset to the published value) and the existing personas (the partial export leaves users out). Review the diff before committing.

New make targets: `event-catalogue`, `event-catalogue-check` (in `verify`), `scim-sync`, `keycloak-export`, `dast`, `check-github`, `verify-release tag=<v>`.

## 3. Makefile (spec)

Recipes use tab indentation. Names are fixed; internals can change.

> **Implemented in S0-3. The repository `Makefile` is now the source of truth.** It differs from the sketch below in these ways:
> - Tests run on Microsoft.Testing.Platform (ADR-003). Filters are `--filter-trait`/`--filter-not-trait`, `--ignore-exit-code 8` tolerates projects with no matching tests, and `coverage` uses `--coverage` plus reportgenerator.
> - The `help` pattern allows digits (`[a-zA-Z0-9_-]`); otherwise `test-e2e` never appears.
> - `format-check` has a recipe and `lint` depends on it. `lint` also runs `scripts/checks/make-targets.sh`.
> - Work owned by later stories is stubbed with `$(call todo,<story>,<message>)`, which prints `TODO(<story>)` and exits 0. `make-targets.sh` rejects a stub without a story ID.

```make
.DEFAULT_GOAL := help
SHELL := /bin/bash
SLN := Crm.slnx
WEB := src/web
HOST := src/Crm.Host

.PHONY: help setup hooks build build-backend build-web run dev \
        test test-unit test-int test-arch test-web test-e2e \
        lint lint-workflows secret-scan format format-check api-client api-client-check \
        db-up db-reset migrate migration-add module-new \
        publish check-module-new verify ai-smoke coverage clean

help:            ## list targets
	@grep -E '^[a-zA-Z_-]+:.*?## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "%-18s %s\n", $$1, $$2}'

setup:           ## restore backend and frontend dependencies
	dotnet tool restore && dotnet restore $(SLN) && pnpm --dir $(WEB) install --frozen-lockfile

hooks:           ## install git hooks that run make verify-fast
	git config core.hooksPath .githooks

build:           ## backend build; also builds the frontend into Crm.Host/wwwroot
	dotnet build $(SLN) -c Debug

build-backend:   ## backend only (skip frontend build)
	dotnet build $(SLN) -c Debug -p:SkipFrontend=true

build-web:       ## frontend only
	pnpm --dir $(WEB) build

run:             ## run the host serving the built frontend (https://localhost:5001)
	dotnet run --project $(HOST) --launch-profile https

dev:             ## backend watch + Vite dev server with proxy
	@trap 'kill 0' INT TERM; \
	dotnet watch --project $(HOST) --launch-profile https -p:SkipFrontend=true & \
	pnpm --dir $(WEB) dev & \
	wait

test-unit:       ## tests that need no database
	dotnet test $(SLN) -p:SkipFrontend=true --filter "Category!=Integration&Category!=Architecture"

test-int:        ## tests needing PostgreSQL
	dotnet test $(SLN) -p:SkipFrontend=true --filter "Category=Integration"

test-arch:       ## architecture tests
	dotnet test tests/Crm.Architecture.Tests -p:SkipFrontend=true

test-web:        ## Vitest
	pnpm --dir $(WEB) test --run

test-e2e:        ## Playwright journeys against the built host and Keycloak (scripts/e2e.sh, S1-9c)
	pnpm --dir $(WEB) test:e2e

test: test-unit test-int test-arch test-web   ## everything except e2e

lint:            ## C# format check, ESLint, Prettier check, vue-tsc
	dotnet format $(SLN) --verify-no-changes
	pnpm --dir $(WEB) lint
	pnpm --dir $(WEB) format:check
	pnpm --dir $(WEB) typecheck

format:          ## apply formatting
	dotnet format $(SLN)
	pnpm --dir $(WEB) format

api-client:      ## regenerate TypeScript API types from OpenAPI
	dotnet build $(HOST) -p:SkipFrontend=true -p:GenerateOpenApi=true
	pnpm --dir $(WEB) api:generate

api-client-check: api-client   ## fail if generated client differs from committed
	git diff --exit-code -- $(WEB)/src/api

db-up:           ## start the dev database service
	docker compose -f .devcontainer/docker-compose.yml up -d db

db-reset:        ## drop, recreate and migrate the dev database (DEV_DB, default crm)
	$(MIGRATOR) --reset      # DOTNET_ENVIRONMENT=Development, ConnectionStrings__Crm from CRM_DB_*

migrate:         ## apply pending migrations
	$(MIGRATOR)

migration-add:   ## make migration-add module=Directory name=AddOrganisation
	@bash scripts/migration-add.sh "$(module)" "$(name)"   # dotnet-ef, module project as startup

module-new:      ## scaffold a module: make module-new name=Directory
	@bash scripts/new-module.sh "$(name)"

check-module-new: ## scaffold a module in a temporary copy and prove it (part of verify)
	@bash scripts/checks/new-module.sh

publish:         ## publish the host (includes wwwroot)
	dotnet publish $(HOST) -c Release -o artifacts/publish

verify: lint build test api-client-check   ## what CI runs

ai-smoke:        ## calls each configured AI provider once (skipped without keys)
	dotnet test tests/Crm.Host.Tests --filter "Category=AiSmoke"

coverage:        ## coverage report
	dotnet test $(SLN) -p:SkipFrontend=true --collect:"XPlat Code Coverage"

clean:
	dotnet clean $(SLN) && rm -rf artifacts $(HOST)/wwwroot $(WEB)/dist
```

## 4. Frontend built by the .NET build

Goal: `dotnet build` produces `src/Crm.Host/wwwroot` from `src/web`, and `dotnet publish` includes it.

`src/Crm.Host/Crm.Host.csproj` (fragment)

```xml
<PropertyGroup>
  <FrontendDir>$(MSBuildThisFileDirectory)..\web\</FrontendDir>
  <SkipFrontend Condition="'$(SkipFrontend)' == ''">false</SkipFrontend>
</PropertyGroup>

<ItemGroup>
  <FrontendInputs Include="$(FrontendDir)src\**;$(FrontendDir)index.html;$(FrontendDir)package.json;$(FrontendDir)pnpm-lock.yaml;$(FrontendDir)vite.config.ts;$(FrontendDir)tsconfig*.json" />
</ItemGroup>

<Target Name="BuildFrontend" BeforeTargets="BeforeBuild"
        Condition="'$(SkipFrontend)' != 'true'"
        Inputs="@(FrontendInputs)" Outputs="$(MSBuildProjectDirectory)\wwwroot\index.html">
  <Exec Command="pnpm install --frozen-lockfile" WorkingDirectory="$(FrontendDir)" />
  <Exec Command="pnpm run build" WorkingDirectory="$(FrontendDir)" />
</Target>

<Target Name="IncludeFrontendInPublish" AfterTargets="ComputeFilesToPublish"
        Condition="'$(SkipFrontend)' != 'true'">
  <ItemGroup>
    <FrontendDist Include="$(MSBuildProjectDirectory)\wwwroot\**" />
    <ResolvedFileToPublish Include="@(FrontendDist)"
        RelativePath="wwwroot\%(RecursiveDir)%(Filename)%(Extension)"
        CopyToPublishDirectory="PreserveNewest" ExcludeFromSingleFile="true" />
  </ItemGroup>
</Target>
```

`src/web/vite.config.ts` must set `build.outDir` to `../Crm.Host/wwwroot` with `emptyOutDir: true`, and in dev proxy `/api` and `/signin-oidc`-style paths to `https://localhost:5001`.

Host wiring in `Program.cs`:

```csharp
app.UseDefaultFiles();
app.UseStaticFiles();                 // serves files generated by the frontend build
app.MapModules();                     // /api/v1/*
app.MapFallbackToFile("index.html");  // SPA routes
```

> **Verified in S0-7 (2026-11-19, .NET SDK 10.0.404). The repository is now the source of truth.**
> - **Static web assets: pitfall confirmed.** After a clean build, `staticwebassets.*.endpoints.json` lists no `wwwroot` files (`"Endpoints":[]`), because the frontend build creates them after evaluation. `MapStaticAssets` would serve nothing, so the host uses `UseDefaultFiles` and `UseStaticFiles`.
> - **Publish: pitfall does not apply. `IncludeFrontendInPublish` is not used.** The SDK target `_IncludePrePublishGeneratedContent` (Microsoft.NET.Sdk.Publish) re-globs `wwwroot/**` at publish time, so a clean `make publish` already contains the SPA. `scripts/checks/publish-contains-spa.sh` (in `make verify`) proves it from a clean state, so if a future SDK changes this, verify fails.
> - **Host wiring** adds `app.MapFallback("/api/{**path}", …)` before the SPA fallback. Without it, `MapFallbackToFile` returns `index.html` for unknown API routes. The SPA fallback is opened with `HostPolicies.Anonymous` (ADR-011).
> - `scripts/checks/frontend-incremental.sh` (in `make verify`) proves that `BuildFrontend` is skipped when inputs are unchanged and reruns when an input changes.

**Pitfall to test, not assume (verify in S0)**: files created during the build may not be in the static-web-asset manifest that `MapStaticAssets` uses, because item globs are evaluated before the target runs. Use `UseStaticFiles` (reads `wwwroot` from disk) and keep the tests below.

Required tests (S0): after `make build`, `GET /` returns the SPA `index.html`; `GET /some/client/route` returns `index.html`; `GET /api/v1/unknown` returns 404 problem details (not HTML); after `make publish`, `artifacts/publish/wwwroot/index.html` exists.

## 5. VS Code

`.vscode/extensions.json` recommends the same extensions as the devcontainer.

`.vscode/settings.json`

```json
{
  "dotnet.defaultSolution": "Crm.slnx",
  "editor.formatOnSave": true,
  "editor.codeActionsOnSave": { "source.fixAll.eslint": "explicit" },
  "[typescript]": { "editor.defaultFormatter": "esbenp.prettier-vscode" },
  "[vue]": { "editor.defaultFormatter": "esbenp.prettier-vscode" },
  "[json]": { "editor.defaultFormatter": "esbenp.prettier-vscode" },
  "[jsonc]": { "editor.defaultFormatter": "esbenp.prettier-vscode" },
  "[markdown]": { "editor.defaultFormatter": "esbenp.prettier-vscode" },
  "eslint.useFlatConfig": true,
  "eslint.workingDirectories": [{ "directory": "src/web" }],
  "vitest.root": "src/web",
  "tailwindCSS.experimental.classRegex": [["class:\\s*['\"`]([^'\"`]*)['\"`]"]],
  "files.exclude": { "**/bin": true, "**/obj": true }
}
```

`.vscode/launch.json` — configurations:

- `Host (.NET)`: `coreclr`, `launch`, program is the built `Crm.Host.dll`, `preLaunchTask: make build-backend`, `env: ASPNETCORE_ENVIRONMENT=Development`, `serverReadyAction` opens the URL.
- `Web (Vue, Chrome)`: `chrome` type, `url: http://localhost:5173`, `webRoot: ${workspaceFolder}/src/web`, `preLaunchTask: web dev`.
- Compound `Full stack` starts both.
- `Attach to Migrator` for migration debugging.

`.vscode/tasks.json` — tasks that call make: `build`, `test`, `test-web`, `lint`, `format`, and a background `web dev` task with a problem matcher so the debugger waits for Vite.

> **Implemented in S0-8. The `.vscode` files are now the source of truth**, checked by `scripts/checks/vscode-config.sh` in `make lint`. They differ from the sketch above in these ways:
> - `Host (.NET)` uses `launchSettingsProfile: "https"` (https://localhost:5001, http://localhost:5000, Development). There is no inline `env`, so F5, `make run` and `make dev` listen on the same URLs.
> - The `web dev` task runs `make dev-web` (Vite only). Every task runs exactly one `make` target.
> - Vitest Explorer reads `vitest.rootConfig: "src/web/vite.config.ts"`. The `vitest.root` key is not a setting of Vitest Explorer 1.52 and was silently ignored.
> - The Vite dev server uses port 5173 (`strictPort`) and proxies `/api` to `https://localhost:5001` with `secure: false`, because the development certificate is untrusted inside the container. The proxy target must be a URL of the `Host (.NET)` launch profile (check G).
> - `make dev` passes `SkipFrontend=true` as an environment variable, because `dotnet watch` reads `-p` as `--project`, so the sketch in §3 cannot work. It uses `wait -n` so that the whole target stops if either process dies. `make check-dev` smoke-tests it.
> - C# Dev Kit 3.40 needs no setting for Microsoft.Testing.Platform (ADR-003). It has no MTP option and detects MTP from `global.json`.

Test running: C# Dev Kit Test Explorer runs and debugs xUnit tests; Vitest Explorer runs the frontend tests; Playwright extension runs e2e. Integration tests appear in Test Explorer and need the `db` service running (it is part of the devcontainer).

## 6. Quality gates in the repo

- `Directory.Build.props`: `Nullable=enable`, `TreatWarningsAsErrors=true`, `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild=true`.
- `.editorconfig` defines C# style; `dotnet format --verify-no-changes` enforces it.
- ESLint flat config (`typescript-eslint`, `eslint-plugin-vue`, `eslint-plugin-tailwindcss` if compatible), Prettier with `prettier-plugin-tailwindcss`.
- `.githooks/pre-commit` runs `make lint` and `make test-unit`; `.githooks/pre-push` runs `make verify`.
- CI (`.github/workflows/ci.yml`) runs `make verify` inside the devcontainer image or an equivalent job, with a PostgreSQL 18 container and `CRM_DB_HOST` set.

## 7. Secrets and AI keys

- Local: `dotnet user-secrets` for the host; `ANTHROPIC_API_KEY` and `OPENAI_API_KEY` come from the developer's shell through `remoteEnv`. Never committed.
- Azure: Key Vault references and managed identity only.
- The repository is public: development-only passwords (PostgreSQL `postgres` user, Keycloak admin, persona passwords, the `crm-web` dev client secret) are published on purpose and must never be reused anywhere else. SAML signing keys for development are generated in post-create and git-ignored.
- AI package set to install (versions from the feed, not from this file): `Microsoft.Extensions.AI`, `Microsoft.Agents.AI`, `Microsoft.Agents.AI.OpenAI`, `Microsoft.Agents.AI.Anthropic`, the official `Anthropic` SDK (it implements `IChatClient`), and the Azure OpenAI client.
