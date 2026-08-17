# Implementation Plan: Taf.Playwright.CSharp

## Overview

Build the framework bottom-up: solution scaffolding → core framework primitives (the part a buyer never edits) → one complete E2E vertical slice against automationexercise.com that proves every architectural claim in the spec (data builder → API-created entity → LIFO cleanup → self-healing element → Allure report) → a second, API-only vertical slice → CI/CD → the Claude Code agents (originally planned last, so their instructions could reference real conventions instead of placeholders) → docs.

**Deviation from the plan above — flagging explicitly:** Phase 5 (Agents), the README half of Phase 6, and Tasks 15–16 of Phase 4 (Allure confirmation + GitHub Actions) were pulled forward and built directly after Phase 2, ahead of Phase 3 (API slice) and Task 17 (Azure Pipelines). This was explicit user request across two separate asks, not a re-ordering of the bottom-up strategy — none of this work depends on Phase 3 existing; the GitHub Actions workflow correctly runs `ApiTests` with 0 tests in the meantime, same as any local `dotnet test` would today. `docs/architecture.md`/`getting-started.md`/ADRs, Phase 3, and Task 17 remain unbuilt and are unaffected by this reordering.

## Architecture Decisions

- **Bottom-up, not horizontal:** Core primitives (Elements, Pages, Api, TestData, Reporting, Configuration) are built once and proven via one full vertical slice before a second slice or CI/agents are added — avoids discovering a Core design flaw after it's been depended on five times.
- **Agents built last, not first:** `test-fixer`/`e2e-test-writer`/etc. instructions need to point at real file paths and real conventions (e.g. "elements go in `Elements/`, always take a `description`") — writing them before the framework exists would mean guessing at conventions instead of documenting them.
- **Addition to spec's project tree — flagging explicitly:** a lightweight `Taf.Playwright.CSharp.Core.Tests` (NUnit, no Reqnroll/browser) is added for two purely-logic pieces that don't need BDD/browser overhead to verify: `ITestDataRegistry` LIFO ordering and self-healing candidate-resolution/fallback logic. Faster feedback than routing pure-logic checks through a full Gherkin+browser scenario. This project wasn't in `spec.md`'s tree — worth a quick sign-off before Phase 1.
- **Allure+Reqnroll adapter risk retired early:** Task 15 (wiring Allure into both test projects) is scheduled right after the first vertical slice compiles, *before* investing in a second slice, CI, or docs — if the Reqnroll-specific Allure adapter turns out to be immature, better to find out and adjust (e.g. fall back to Allure.NUnit annotations) while only one slice exists.
- **automationexercise.com accessed only through typed API clients / Page Objects**, never directly from step defs or hooks — if the public site changes markup/endpoints later, the fix is localized to `Sample.*` projects, not scattered across tests.

## Task List

### Phase 0: Foundation / Scaffolding

- [x] Task 1: Solution & project scaffolding
- [x] Task 2: Configuration layer

### Checkpoint: Foundation — PASSED
- [x] `dotnet build` succeeds for the whole solution
- [x] `dotnet test` runs cleanly (zero tests, zero errors)
- [x] Human review before starting Phase 1 (Core.Tests addition confirmed by user)

### Phase 1: Core Framework Primitives — COMPLETE

- [x] Task 3: `UiElement` base + self-healing resolution + `HealingReporter` skeleton (real bug found & fixed via testing: `WaitForAsync` timeout throws `System.TimeoutException`, not `PlaywrightException`)
- [x] Task 4: Concrete element types (Button, TextInput, Dropdown, Checkbox, Text, Link)
- [x] Task 5: `BasePage` + browser/context factory (DI-scoped per scenario) — verified live against automationexercise.com
- [x] Task 6: `BaseApiClient` (Facade over `HttpClient`) — verified live against the real API (34 products deserialized)
- [x] Task 7: `ITestDataRegistry` (LIFO) + `IDataBuilder<T>` contract
- [x] Task 8: Allure reporting helpers + healing-report attachment — `UiElement.ExecuteAsync` now routes through Allure directly (deliberate: no `IStepReporter` abstraction for a single-backend template)
- [x] Task 8b: `Taf.Playwright.CSharp.Core.Tests` — 6/6 unit tests passing (LIFO order, LIFO failure-resilience, self-healing fallback/failure/primary-success) — self-healing tests use a **real launched Chromium**, not mocks (deviation from "browser-free," documented in `todo.md`: this is what caught the real bug above)

### Checkpoint: Core Framework — PASSED
- [x] `Taf.Playwright.CSharp.Core` builds standalone (no Sample/Test project references — only the reverse)
- [x] `dotnet test tests/Taf.Playwright.CSharp.Core.Tests` — 6/6 green
- [x] Core API shape proven against real targets (real browser, real automationexercise.com site and API), not just compiled — ready to build the sample layer on top

### Phase 2: E2E Vertical Slice (Login flow, API-created user) — COMPLETE

- [x] Task 9: `Sample.TestDataBuilders` — `UserBuilder` (Bogus-backed, fluent `WithEmail()`); `User` entity lives in `Sample.ApiClients` instead (architecture decision — see `todo.md`)
- [x] Task 10: `Sample.ApiClients` — `UserApiClient` (create/delete via form-urlencoded, validates the JSON body's `responseCode` since this API always returns HTTP 200 regardless of outcome), registers created users with `ITestDataRegistry`
- [x] Task 11: `Sample.PageObjects` — `HomePage` + `LoginPage` (scope-reduced from Home/Signup-Login/Account-Created — see `todo.md`); elements declared with `description` + locator candidates; **`HomePage.LoggedInAsText` ships with a deliberately stale primary locator + working fallback** (the self-healing proof point from spec) — verified live, exactly 1 healing event reported every run
- [x] Task 12: E2E feature file + action-grouped step defs + hooks — full story proven live: Bogus user → created via API → registered for cleanup → used to log in via real UI → torn down LIFO. Two real Reqnroll+MS.DI framework bugs found and fixed along the way (binding-class resolution goes through MS.DI directly, not BoDi; scope teardown calls synchronous `Dispose()` and crashes on `IAsyncDisposable`-only services) — see `todo.md` for full detail

### Checkpoint: First Vertical Slice — PASSED
- [x] `dotnet test tests/Taf.Playwright.CSharp.E2ETests` passes locally against automationexercise.com — run twice consecutively to confirm stability, not a fluke
- [x] Allure results generated and inspected directly (not just "did the test pass"): passing scenario, and a "Self-Healing Report" attachment on the `AfterScenario` fixture with the exact expected healing event content
- [x] Whole-solution re-run confirms nothing regressed: `Core.Tests` 6/6, `E2ETests` 1/1, `ApiTests` 0 (expected, Phase 3 not started)
- [x] Human review requested before proceeding to Phase 3 — this is the "does the whole story actually work" gate before duplicating the pattern into API tests

### Phase 3: API-Only Vertical Slice

- [ ] Task 13: Extend `Sample.ApiClients` for a pure-API flow (e.g. create account → GET/verify → delete)
- [ ] Task 14: API feature file + step defs + hooks (LIFO cleanup, no browser)

### Checkpoint: API Slice
- [ ] `dotnet test tests/Taf.Playwright.CSharp.ApiTests` passes
- [ ] Allure shows request/response attachments for the API scenario

### Phase 4: Reporting & CI/CD

**Partially pulled forward, same as Phase 5/README** — per explicit user request, Tasks 15–16 (Allure wiring confirmation + GitHub Actions) were done ahead of Task 17 (Azure Pipelines, still open) and ahead of Phase 3 (API-only slice, still open — so the CI's `dotnet test` currently exercises `Core.Tests` + the one E2E scenario; `ApiTests` runs with 0 tests, same "expected" state noted after Task 12).

- [x] Task 15: Allure adapter wiring — confirmed live, no `allureConfig.json` needed (default output path works); only the E2E scenario is visible in a generated report until Phase 3 adds API scenarios
- [x] Task 16: GitHub Actions workflow — build, install Playwright's Chromium, run the solution's tests, generate + publish the Allure report to GitHub Pages via GitHub's native Pages deployment (`actions/upload-pages-artifact` + `actions/deploy-pages`); every step verified locally before being committed. **Real deviation from the first attempt**: initially wired via `peaceiris/actions-gh-pages` + `simple-elf/allure-report-action` (branch-based publish with cross-run history merging) — this failed on the very first live push (`git checkout --orphan gh-pages` silently landed the commit on `master` instead, so `git push origin gh-pages` had nothing to push; root cause not fully explained, not worth chasing further in a third-party action). Replaced with GitHub's own Pages deployment actions, which don't do any branch/orphan git manipulation — the tradeoff is each run's report replaces the last one instead of accumulating trend history across runs.
- [ ] Task 17: Azure Pipelines YAML — equivalent build/test, publish Allure as a pipeline artifact (cannot be live-executed without a real ADO org — see Risks)

### Checkpoint: CI/CD
- [x] GitHub Actions run is green on a real push, Allure report reachable via public link — https://github.com/VladyslavKostin/taf-playwright-csharp/actions, report at https://vladyslavkostin.github.io/taf-playwright-csharp/ (confirmed HTTP 200)
- [ ] `azure-pipelines.yml` passes YAML validation (no live run possible — accepted limitation)

### Phase 5: Claude Code Agents

**Revised before any agent was built** — replaces the original 4-agent design (`e2e-test-writer`/`api-test-writer`/`test-fixer`/`test-orchestrator`) with a more granular 7-agent design. `test-fixer`'s "diagnose a failure" role is folded into `bug-creator` (writes a report; doesn't patch code — a suggested fix routes back through the builder agents like any other change). Only `test-orchestrator` and `researcher-agent` get dispatch power (the `Task` tool); every other agent is a leaf writer, so delegation stays centralized and auditable. `.mcp.json` (committed, official Playwright MCP server) and `.vscode/settings.json` (Cucumber step navigation) were added alongside this phase since `researcher-agent`/`pageobject-creator`/`test-plan-creator`/`bug-creator` depend on Playwright MCP being available.

- [x] Task 18: `pageobject-creator.md` — creates/extends `Sample.PageObjects` classes; tools: Playwright MCP, file read/write; enforces mandatory element `description`, factory-method-only element construction, direct `UrlPath` navigation, DI registration in `TestDependencies.CreateServices()`
- [x] Task 19: `step-creator.md` — creates/extends step-definition classes under `Steps/`, grouped by reusable action (not per-feature); enforces no raw Playwright calls in steps, Shouldly assertions, LIFO registration ownership stays with the API client that creates an entity
- [x] Task 20: `feature-test-creator.md` — writes `.feature` files wiring existing steps together; leaf agent (no `Task` tool) — verifies every step line binds to a real method by grepping `Steps/` rather than assuming
- [x] Task 21: `test-plan-creator.md` — given a page/story/coverage gap, drafts a test-plan doc (candidate cases, priority, existing-coverage cross-check) under `docs/test-plans/` for engineer review; output is a proposal, never itself a `.feature` file
- [x] Task 22: `bug-creator.md` — given a failing test/anomaly, checks the self-healing report before assuming a real defect, writes a bug report under `docs/bug-reports/`; deliberately has no `Edit` tool
- [x] Task 23: `researcher-agent.md` — browses a live page via Playwright MCP, cross-checks existing `.feature`/Page Object coverage, dispatches `test-plan-creator` directly for gaps, then `test-orchestrator` once a plan is approved
- [x] Task 24: `test-orchestrator.md` — single entry point; routes to `pageobject-creator`/`step-creator`/`feature-test-creator`/`bug-creator`/`test-plan-creator` in dependency order (Page Objects → steps → feature, always last); never edits files itself

### Checkpoint: Agents
- [ ] Manually invoke `test-orchestrator` with a sample "build a test" request in Claude Code; confirm it reads existing state before dispatching, routes builders in the right order, and produces a working `.feature` + steps + Page Object chain
- [ ] Manually invoke `researcher-agent` with a live page URL; confirm it browses via Playwright MCP, correctly reports existing coverage vs. gaps, and dispatches `test-plan-creator` for a genuine gap
- [ ] Manually invoke `bug-creator` against an intentionally-broken locator; confirm it identifies drift via the healing report/exception message rather than mis-filing it as a product bug, and that it writes a report without touching code
- [ ] Human review of all 4 agent definitions

### Phase 6: Docs & Polish

- [x] Task 25 (Root `README.md`, done early): sales-facing overview with architecture/self-healing/lifecycle/agent-orchestration diagrams, "adding a new test" walkthrough, install/run instructions, and CI/Allure-report badges (added once Task 16 landed) — built ahead of Tasks 26–29 since it didn't depend on the deeper `docs/` set below, and the agent suite (Phase 5) needed to exist first to document
- [ ] Task 26: `docs/architecture.md` — every design pattern named + why (Factory, Facade, Component Object, Strategy for self-healing, DI-scoped-per-scenario, LIFO registry, Builder)
- [ ] Task 27: `docs/getting-started.md` — clone → swap `Sample.*` for your app → run
- [ ] Task 28: `docs/azure-devops-mcp-setup.md` — generic wiring, placeholder org/project/PAT
- [ ] Task 29: `docs/adr/` — key ADRs (Reqnroll+NUnit choice, HttpClient over RestSharp, custom self-healing over Healenium, no static drivers, LIFO registry)

### Checkpoint: Complete
- [ ] Every item in `spec.md`'s Success Criteria is checked off
- [ ] Ready for review as the sellable v1

## Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| automationexercise.com changes markup/API without notice | Med | All access goes through typed `Sample.ApiClients`/`Sample.PageObjects` — a break is a localized fix, not a scattered one |
| Reqnroll-specific Allure adapter is immature/incompatible | Med | Verified early (Task 15, right after the first slice), before a second slice/CI/docs are built on top |
| Self-healing scope creep (tempting to add heuristic/AI matching) | Low | Explicitly scoped in spec to ordered-candidate-list only; call this out again if a task starts pulling in ML/fuzzy-matching |
| GitHub Pages + Allure publish pipeline is fiddly in Actions | Med | Use an established GitHub Action for Allure→Pages publishing rather than hand-rolling the report-hosting step |
| Azure Pipelines can't be live-tested (no real ADO org) | Low | Accepted limitation — YAML validated, not executed; documented as such in `docs/` |
| ADO MCP has no real org to validate integration against | Low | Agents designed to ask for org/project details rather than assume connectivity; docs marked as generic/unverified |

## Open Questions

None blocking. One sign-off requested inline: the `Taf.Playwright.CSharp.Core.Tests` project (Architecture Decisions, above) is an addition to the tree in `spec.md` — flag now if you'd rather verify LIFO/self-healing logic only through the BDD slices instead.
