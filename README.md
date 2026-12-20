# CRM implementation pack

[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/tnbozman/crm/badge)](https://scorecard.dev/viewer/?uri=github.com/tnbozman/crm) [![CI](https://github.com/tnbozman/crm/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/tnbozman/crm/actions/workflows/ci.yml)

A set of markdown files for building the CRM incrementally with Claude, test first, one sprint at a time. Sprints are units of work, not calendar fortnights; progress is governed by human-signed milestone gates (`docs/sprints/00-sprint-plan.md`).

**Revision 2 (December 2026).** The repository is open source and the plan now includes GitHub DevSecOps (new sprint S2A), standards-based identity with OIDC, SAML 2.0 and SCIM 2.0 tested against Keycloak in the devcontainer (S1-6a/6b, new sprint S2B), OpenTelemetry with a log event catalogue (S2-4), composition and DI rules and a regression strategy (`CLAUDE.md`, `docs/testing.md`), and standards-based data access (ADR-016, S23-5). Completed S0 and S1 stories are unchanged. `docs/roadmap-revision-2.md` lists every file that changed.

## Contents

| File | Purpose |
| --- | --- |
| `CLAUDE.md` | Standing instructions Claude reads every session: TDD rules, architecture and security rules, commands |
| `docs/architecture.md` | Modular monolith design, communication, identity, AI, testing layers, decisions to confirm |
| `docs/environment.md` | Devcontainer, Makefile, frontend-in-dotnet-build, VS Code configuration (specification for Sprint 0) |
| `docs/compliance-matrix.md` | Essential Eight ML3 and NIST 800-171 controls mapped to sprints and stories |
| `docs/testing.md` | Test pyramid, regression strategy, fixtures, observability and identity tests |
| `docs/observability/event-catalogue.md` | Log event catalogue (generated from code from S2-4) |
| `docs/adr/0xx-*.md` | Proposed ADRs added in revision 2 (004 revised, 016, 018, 019); ADR-017 (SAML library) is decided by the S2B-1 spike |
| `docs/sprints/00-sprint-plan.md` | All 33 sprints, releases, epics and milestone gates |
| `docs/sprints/s00-…` to `s30-…`, `s02a-…`, `s02b-…` | One file per sprint, each with goal, demo, entry criteria, stories with tests-first lists, evidence and a kickoff prompt |

## How to work

1. Open the repo in the devcontainer. Start Claude Code (or your Claude client) in the repo root so `CLAUDE.md` loads.
2. Pick the next unticked story in the current sprint file. Paste the **story prompt** below.
3. Let Claude write the failing test, run it, make it pass, refactor, commit. Review each commit.
4. When all stories are ticked, run the **sprint review prompt**, then the sprint's *Demo* script yourself.
5. Before starting each sprint, run the **refresh prompt** so the file is adjusted to what the code now looks like.

Keep one story per Claude session or per conversation segment. Small, reviewed commits beat large generated changes.

## Prompts

**Story prompt**

```
Read CLAUDE.md and docs/sprints/<file>.md. Implement story <ID> using strict TDD.
Start by restating the story and listing the tests you will write first.
Write the first failing test and run it before any production code.
Work in small red-green-refactor steps, commit after each green step, and finish with make verify.
Tick the story in the sprint file and add the evidence notes. Do not start another story.
```

**Sprint kickoff prompt**

```
Read CLAUDE.md, docs/architecture.md and docs/sprints/<file>.md.
Check every entry criterion for sprint <N>. Report which are met and which are not.
Propose the order of stories and any risks. Do not write code yet.
```

**Gate prompt**

```
Read docs/sprints/00-sprint-plan.md (gate <G#>) and the evidence under docs/evidence/.
For each gate item, say whether evidence exists, link it, and list what I must check or sign myself. Do not sign anything.
```

**Sprint review prompt**

```
Review the work for sprint <N> against docs/sprints/<file>.md and docs/compliance-matrix.md.
List: stories not ticked, Done-when items not evidenced, tests that are skipped or weak, any module boundary or
security rule from CLAUDE.md that was bent, and any follow-ups. Run make verify and report the result.
```

**Refresh prompt (before each sprint)**

```
Read CLAUDE.md, docs/architecture.md and docs/sprints/<file>.md.
Compare the stories with the code and ADRs as they now exist. Propose edits to the sprint file only where
reality has changed (renamed types, decisions made, stories already done, new risks). Show me the diff; do not implement.
```

## Assumptions and flags

- **OpenVue** was confirmed in the S0-6 spike: `openvue` 1.1.1, MIT, a fork of MIT PrimeVue 4, with unstyled mode working with Tailwind pass-through. See `docs/adr/001-ui-library.md` for risks and the in-house PrimeVue fork fallback.
- **ASP.NET Core Identity** is used in external-login-only mode, so the CRM never holds passwords. Sign-in is standards-based (OIDC, SAML 2.0) and provisioning is SCIM 2.0. Keycloak plays the IdP locally; Entra ID is the production IdP through the same standards (S3-5).
- **Keycloak's SCIM API (26.8) is inbound only**: other systems provision into Keycloak; Keycloak does not push users to applications. Local SCIM testing therefore uses `make scim-sync` (reads Keycloak, writes the CRM) plus a conformance suite run against both. Recheck at S2B kickoff.
- **"OBDC" was read as ODBC**, meaning standards-based database access. The plan keeps data access provider-agnostic through EF Core (PostgreSQL since December 2026, provider-specific code behind adapters, ADR-016) and offers read-only reporting views for tools that connect through the standard ODBC/JDBC drivers (S23-5). If you meant something else, change ADR-016 before S2.
- **Claude and OpenAI APIs** are supported behind `IChatClient`. For Essential Eight and 800-171 purposes the production default is Azure OpenAI in an Australian region; direct provider APIs are development-only with synthetic data until you approve them (ADR-008).
- **pnpm**, **xUnit v3**, SQL `LIKE` search for the MVP and the `Crm.Migrator` approach to migrations are defaults you can change through ADRs.
- There are no dates. Each sprint ends with a demo you perform; gates G0 to G8 need a named person's sign-off.
- Package versions are deliberately not pinned in these files. Claude must query the feed and use current stable releases.
