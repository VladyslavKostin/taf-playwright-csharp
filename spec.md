# Spec: Playwright C# Test Automation Framework (Portfolio Template)

## Objective

Build a sellable, production-quality **Test Automation Framework (TAF) template** in Playwright + C#, published on the author's personal brand site, that:

- Demonstrates senior-level AQA engineering practice (SOLID, OOP, design patterns) to other engineers and potential buyers.
- Can be **dropped into a client's codebase**: a buyer copies the `src/` framework projects, writes their own Page Objects / API clients / features against their own app, and never has to touch framework internals.
- Covers both **E2E (UI)** and **API** testing from one solution, sharing infrastructure (config, data builders, reporting, cleanup).
- Ships **working AI agents** (Claude Code subagents) that write and fix tests inside the framework's conventions — a differentiator for the sale.
- Elements are **self-describing and self-healing**: every locator carries a human-readable description of what it is and where it lives, and resolves through an ordered list of fallback locator strategies so minor UI drift doesn't break the suite outright — differentiator #2.

**Users:**
1. **Buyers/AQA engineers** who clone the template into their own project as a starting point.
2. **Visitors to the portfolio site** evaluating the author's skill level via the public repo, CI badges, and published Allure report.

**Success looks like:** a stranger can clone the repo, run one command to install browsers, run `dotnet test`, see a green Allure report, and understand — from code + docs — *why* it's structured this way, well enough to extend it for their own app the same day.

## Decisions Made (from clarifying questions)

| Area | Decision |
|---|---|
| Demo target | **automationexercise.com** — has both a UI *and* a public REST API on the same domain, so one demo user/product entity can be created via API and consumed in a UI test, then cleaned up LIFO, which is the whole point of item 5. |
| BDD runner stack | Reqnroll + **NUnit** + Shouldly |
| Assertions library | **Shouldly**, not FluentAssertions — FluentAssertions v8+ requires a paid Xceed license for companies above a revenue threshold, which would silently impose a licensing obligation on buyers of this template. Shouldly is MIT-licensed with a very similar fluent syntax. |
| CI/CD | **Both** GitHub Actions (public, publishes Allure report to GitHub Pages) and Azure Pipelines (enterprise-style buyers, pairs with the Azure DevOps MCP integration) |
| Agents (item 9) | **Claude Code subagents** — real `.claude/agents/*.md` files committed to the repo, usable the moment a buyer opens it in Claude Code. **Revised during Phase 5 planning**: the original 4-agent design (`e2e-test-writer`, `api-test-writer`, `test-fixer`, `test-orchestrator`) was replaced before any were built, in favor of a more granular 7-agent design — see Project Structure below and `tasks/plan.md` Phase 5. `test-fixer`'s "diagnose a failure" role was folded into `bug-creator` (which writes a report, not a patch — code fixes go through the same builder agents as new coverage). |
| Product/namespace naming | This is the first of a planned **family of TAF templates across both tools and languages** (next up: Playwright in TypeScript), so the root namespace encodes both: **`Taf.<Tool>.<Language>`** → this one is **`Taf.Playwright.CSharp`** (future: `Taf.Playwright.TypeScript`, `Taf.Selenium.Java`, ...) — consistent branding across the product line regardless of which axis changes. Within it, framework-the-buyer-keeps and demo-the-buyer-replaces are named distinctly (see Project Structure). |
| Licensing | **No OSS license.** No `LICENSE` file; repo is proprietary by default (`© <year>, all rights reserved`). Actual sale/usage terms are handled outside this template's scope. |
| Azure DevOps MCP | **No real ADO org available.** Integration is documented generically only — placeholder org/project/PAT in `docs/`, agent instructions show the wiring pattern (how a test case ID becomes a generated `.feature` file) without a live connection. Buyer plugs in their own ADO org. |

## Tech Stack

- **.NET 8 (LTS)**, C# 12, nullable reference types enabled
- **Playwright for .NET** — browser automation
- **Reqnroll** — BDD/Gherkin (SpecFlow's actively-maintained successor)
- **NUnit** — test runner underneath Reqnroll
- **Shouldly** — assertions (MIT-licensed; FluentAssertions v8+ requires a paid license for larger companies, which is unsuitable for a template sold onward)
- **Bogus** — fake data generation, wrapped by custom data builders
- **HttpClient** (typed clients, `IHttpClientFactory`) — API layer, no heavy REST wrapper dependency
- **Allure.Reqnroll / Allure.NUnit** adapter — reporting
- **Microsoft.Extensions.DependencyInjection** + Reqnroll's native container — DI throughout (no static drivers/singletons)
- **Microsoft.Extensions.Configuration** — environment-based config (`appsettings.{Environment}.json` + env var overrides)
- **Playwright MCP** — declared in the committed `.mcp.json`; used during authoring by `pageobject-creator` (accurate locators), `test-plan-creator`/`bug-creator` (inspecting live page state), and `researcher-agent` (browsing a page to assess coverage) — as well as by an engineer directly
- **Azure DevOps MCP** — used by `test-plan-creator` to pull a test case's title/steps from ADO Test Plans, and `feature-test-creator` to scaffold the matching `.feature` file for coverage traceability (wiring documented generically, placeholder org/project/PAT, since no live ADO org is connected to this template)

## Commands

```
Restore & build:          dotnet build
Install Playwright browsers: dotnet run --project tools/Taf.Playwright.CSharp.BrowserInstaller -- install --with-deps
Run all tests:             dotnet test
Run E2E only:              dotnet test tests/Taf.Playwright.CSharp.E2ETests
Run API only:               dotnet test tests/Taf.Playwright.CSharp.ApiTests
Format:                    dotnet format
Generate Allure report:    allure generate allure-results -o allure-report --clean
View Allure report:        allure open allure-report
```

## Project Structure

```
Taf.Playwright.CSharp.slnx
src/
  Taf.Playwright.CSharp.Core/                  # Reusable, app-agnostic. This is what a buyer never edits.
    Configuration/                      # Strongly-typed settings, env resolution
    Drivers/                            # Playwright browser/context factory (Factory pattern), scoped via DI per scenario
    Elements/                           # UiElement base (description + ordered locator candidates, self-healing resolution) + Button, TextInput, Dropdown, Checkbox, Text, Link (Component Object pattern)
    Pages/                              # BasePage — UrlPath, NavigateTo(), WaitForLoaded()
    Api/                                # BaseApiClient (Facade over HttpClient), IApiEndpoint<T>
    TestData/                           # ITestDataRegistry (LIFO cleanup stack), IDataBuilder<T> contract
    Reporting/                          # Allure attachment helpers (screenshots, request/response logs, trace files) + HealingReporter (per-run self-healing summary)
  Taf.Playwright.CSharp.Sample.PageObjects/    # Demo-site POs (HomePage, LoginPage, ProductsPage, CartPage, ...) — buyer replaces this with their own app's POs
  Taf.Playwright.CSharp.Sample.ApiClients/     # Demo-site API clients (UserApiClient, ProductApiClient, ...) — buyer replaces this
  Taf.Playwright.CSharp.Sample.TestDataBuilders/ # Bogus-backed builders (UserBuilder, ProductBuilder) implementing IDataBuilder<T> — buyer replaces this
tests/
  Taf.Playwright.CSharp.Core.Tests/    # Browser-free NUnit unit tests for pure Core logic (LIFO order, self-healing resolution) — see Architecture Decisions in tasks/plan.md
  Taf.Playwright.CSharp.E2ETests/
    Features/                # .feature files grouped by capability (Registration, Login, Cart, Checkout)
    Steps/                   # Step definitions grouped by reusable ACTION, not by feature (RegistrationSteps, CartSteps, CommonSteps) — call only PageObject methods, never raw Playwright
    Hooks/                   # Scenario lifecycle: browser context, Allure attachments, LIFO cleanup trigger
    appsettings.json, appsettings.Development.json
  Taf.Playwright.CSharp.ApiTests/
    Features/
    Steps/
    Hooks/
    appsettings.json, appsettings.Development.json
tools/
  Taf.Playwright.CSharp.BrowserInstaller/  # Tiny console shim: `dotnet run --project tools/... -- install --with-deps`. Calls Microsoft.Playwright.Program.Main in-process — PowerShell-free, cross-platform alternative to the generated playwright.ps1 script (which requires pwsh, not guaranteed present on macOS/Linux dev machines or CI images)
.claude/agents/
    pageobject-creator.md       # Creates/extends Page Object classes in Sample.PageObjects
    step-creator.md             # Creates/extends step-definition classes, grouped by reusable action
    feature-test-creator.md     # Writes .feature files wiring existing steps together (leaf agent, no dispatch)
    test-plan-creator.md        # Given a page/story/gap, drafts a test-plan doc under docs/test-plans/ for engineer review
    bug-creator.md              # Given a failing test/anomaly, checks the healing report first, writes a bug report under docs/bug-reports/ — never edits code
    researcher-agent.md         # Browses a live page via Playwright MCP, checks coverage, dispatches test-plan-creator then test-orchestrator
    test-orchestrator.md        # Single entry point: routes to the builder/report specialists above, never edits files itself
.mcp.json                      # Official Playwright MCP server, so researcher-agent (and the other MCP-using agents) work out of the box
.vscode/settings.json          # Cucumber extension glue/features config — step navigation from .feature files, committed on purpose (see .gitignore)
.vscode/extensions.json        # Recommends the Cucumber, Mermaid-preview, and C# extensions on first open
.github/workflows/ci.yml       # build, test, publish Allure to GitHub Pages
azure-pipelines.yml            # build, test, publish Allure as pipeline artifact
docs/
  architecture.md              # design patterns used and why (selling point doc)
  getting-started.md           # buyer onboarding: clone → adapt → run
  azure-devops-mcp-setup.md    # generic ADO MCP wiring (placeholder org/project/PAT) since no live ADO org is connected
  adr/                         # key decisions as ADRs
  test-plans/                  # test-plan-creator's output — proposed coverage awaiting engineer review
  bug-reports/                 # bug-creator's output — investigated failures/anomalies
```

Namespace convention: `Taf.Playwright.CSharp.Core.*`, `Taf.Playwright.CSharp.Sample.*`. Future sibling templates (`Taf.Playwright.TypeScript`, `Taf.Selenium.Java`, ...) follow the same `Taf.<Tool>.<Language>.Core` / `Taf.<Tool>.<Language>.Sample.*` split.

## Code Style

```csharp
namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class Dropdown : UiElement
{
    public Dropdown(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task SelectByTextAsync(string optionText) =>
        ExecuteAsync(nameof(SelectByTextAsync),
            locator => locator.SelectOptionAsync(new SelectOptionValue { Label = optionText }));

    public Task<string> GetSelectedTextAsync() =>
        ExecuteAsync(nameof(GetSelectedTextAsync), locator => locator.InputValueAsync());
}
```

**Design note (settled during implementation, not the original illustrative sketch):** the healing reporter and probe timeout are explicit constructor parameters, not ambient/static state — keeping elements fully DI-clean. Rather than making every Page Object thread those two values through manually, `BasePage` exposes small factory methods (one per element type) that supply them, so Page Object code still reads as declaratively as the original sketch:

```csharp
public Dropdown CountryDropdown => Dropdown(
    description: "Country dropdown in the shipping address form",
    Page.GetByTestId("country-select"),                       // primary: stable test id
    Page.GetByLabel("Country"),                                // fallback 1: accessible label
    Page.Locator("select[name='country']"));                   // fallback 2: last-resort CSS
```

- File-scoped namespaces, one public type per file.
- `Async` suffix on every async method; no `async void` outside event handlers.
- Interfaces prefixed `I`; DI-constructed, never `new`'d directly inside business logic (`Taf.Playwright.CSharp.Core` exposes factories/interfaces, not concrete news).
- No static mutable state (no static `Page`/`Driver` — everything scoped via Reqnroll's DI container per scenario) — this is a hard rule, it's the #1 anti-pattern the framework is meant to showcase *avoiding*.
- Step definition methods read like the Gherkin step and delegate in 1–3 lines to a Page Object / API client method — no assertions or Playwright calls inline beyond that delegation.
- **Every `UiElement` requires a `description`** (constructor parameter, not optional) — used in Allure step names, exception messages, and healing reports. A locator with no description is a code smell the framework should make impossible to write.

## Self-Healing Elements

Every `UiElement` accepts an ordered list of **locator candidates** instead of one fixed locator — the Strategy pattern applied to element resolution:

- `UiElement.ExecuteAsync(action, act)` tries `locatorCandidates` in order, each with a short probe timeout (configurable, default ~2s). The first candidate that resolves (attached + actionable) is used for the real action.
- **Success on a fallback candidate is still a signal, not a silent pass.** It's logged and attached to Allure as a warning-level entry — `⚠ Healed: "Country dropdown in the shipping address form" — primary locator failed, resolved via candidate #2 (GetByLabel)` — so drift gets surfaced during a normal CI run instead of hiding until the last fallback also breaks.
- If **all** candidates fail, throw a single `ElementNotFoundException` whose message is built from the `description` plus every attempted candidate's selector — this is what makes a failure readable in Allure/CI logs without opening the code (`"Country dropdown in the shipping address form" not found — tried: [data-testid=country-select], label="Country", select[name='country']`).
- A `HealingReporter` (in `Reporting/`) aggregates healing events per test run and attaches a summary to the Allure report — a maintenance signal for which elements have drifted and should have their primary locator updated.
- Configurable per environment: `Configuration.SelfHealing.Enabled` (default `true`) and `.ProbeTimeoutMs`. CI can optionally run a stricter profile (`Enabled=false`) to fail fast on any drift instead of healing through it — useful right before a release.
- This is intentionally simple custom logic (ordered candidates + a probe timeout), not an external self-healing service/AI locator-repair product — keeps the template dependency-light and fully explainable in `docs/architecture.md`.

## Testing Strategy

- **Levels:** E2E (Reqnroll + Playwright, real browser) and API (Reqnroll + HttpClient, no browser) as two separate test projects sharing `Taf.Playwright.CSharp.Core`.
- **BDD steps are organized by reusable action**, not duplicated per feature: e.g. one `"I create a new account with the following data:"` step, implemented once, used across Registration, Checkout-as-new-user, etc.
- **Test data lifecycle:** every entity created (via API, for setup or as part of the test) is registered with `ITestDataRegistry` at creation time; an `AfterScenario` hook pops and executes cleanup in **LIFO** order regardless of pass/fail, so dependent entities (e.g. order before user) are torn down safely.
- **Data generation:** Bogus-backed builders implementing `IDataBuilder<T>` with fluent `With...()` overrides for test-specific values, sane random defaults otherwise.
- **Reporting:** every scenario attaches to Allure — steps, screenshots on failure, HTTP request/response for API tests, Playwright trace on failure.
- **CI gate:** both GitHub Actions and Azure Pipelines run the full suite on PR; Allure report published on every run (GitHub Pages / pipeline artifact).

## Boundaries

- **Always:** run `dotnet test` before considering a task done; register every created entity for LIFO cleanup; keep step definitions free of raw Playwright/HTTP calls; add a `UrlPath` + direct-navigation method on every new Page Object; give every `UiElement` a human-readable `description`; document new design-pattern usage in `docs/architecture.md`.
- **Ask first:** adding a new NuGet dependency, changing target framework/runner (NUnit → xUnit etc.), changing or adding a demo target site, restructuring the `src/`/`tests/` split, changing what the agents are allowed to touch, adopting an external self-healing/AI-locator service in place of the custom candidate-list approach.
- **Never:** commit secrets or API keys (config via `appsettings` + CI secrets/user-secrets only); hardcode absolute URLs outside configuration; leave a skipped/ignored test without a documented reason; put UI and API concerns in the same class; add a static/singleton browser or HTTP client; construct a `UiElement` without a `description`; let a healing event pass without being logged/reported.

## Success Criteria

- [ ] Solution builds and `dotnet test` passes locally and in both CI pipelines against the chosen public demo site.
- [ ] At least one E2E flow and one API flow demonstrate the full story: Bogus-built data → entity created via shared API client → registered for cleanup → used in a UI scenario → torn down LIFO in hooks.
- [x] Allure report auto-publishes and is reachable via a public link from the GitHub Actions run — https://vladyslavkostin.github.io/taf-playwright-csharp/ (confirmed live, HTTP 200). Currently reflects only the E2E scenario + `Core.Tests`; `ApiTests` will add its own scenario once Phase 3 lands.
- [ ] `docs/architecture.md` names every design pattern used (Factory, Facade, Builder, Component Object, DI-scoped-per-scenario, LIFO registry) and why.
- [ ] All 7 Claude Code subagents exist, are documented with an example usage transcript, and `test-orchestrator` can route a request to the correct specialist(s) — including the `researcher-agent` → `test-plan-creator` → `test-orchestrator` handoff chain for coverage-gap requests.
- [ ] A second, empty "client" project can reference `Taf.Playwright.CSharp.Core` and get a working PageObject + API client + first passing test without modifying anything under `src/Taf.Playwright.CSharp.Core`.
- [ ] `docs/azure-devops-mcp-setup.md` documents the ADO MCP wiring generically (placeholder org/project/PAT) so a buyer with their own ADO org can plug it in without needing a live connection during development of this template.
- [ ] At least one Page Object element ships with a deliberately stale primary locator plus a working fallback candidate — the demo run stays green and the Allure report shows the healing warning, proving self-healing and the description-driven reporting both work end-to-end.

## Open Questions

None blocking — all resolved. Naming, licensing, ADO scope, and demo target are captured in **Decisions Made** above. Ready to proceed to Phase 2 (Plan).
