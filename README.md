# Taf.Playwright.CSharp

[![CI](https://github.com/VladyslavKostin/taf-playwright-csharp/actions/workflows/ci.yml/badge.svg)](https://github.com/VladyslavKostin/taf-playwright-csharp/actions/workflows/ci.yml)
[![Allure Report](https://img.shields.io/badge/Allure-report-orange)](https://vladyslavkostin.github.io/taf-playwright-csharp/)

A **Test Automation Framework (TAF) template** in Playwright + C# — Reqnroll/BDD for UI and API testing, self-healing elements, LIFO test-data cleanup, Allure reporting, and a suite of Claude Code agents that write tests inside the framework's own conventions.

It's built to be **dropped into a client's codebase**: keep `src/Taf.Playwright.CSharp.Core` as-is, and build against it however you like in the `Sample.*` projects and `tests/` — replace the demo Page Objects/API clients/data builders with your own, extend them, add entirely new ones, whatever the app needs. `Core` never has to change.

The included demo (`Sample.*` projects + the `Login` feature) runs against the public site [automationexercise.com](https://automationexercise.com) — chosen because it exposes both a UI *and* a REST API on the same domain, so a demo user can be created via API and consumed in a UI test, then torn down LIFO.

---

## Contents

- [Architecture](#architecture)
- [How self-healing works](#how-self-healing-works)
- [Scenario lifecycle](#scenario-lifecycle)
- [Adding a new test](#adding-a-new-test)
- [Using the AI agents](#using-the-ai-agents)
- [Installing & running](#installing--running)

---

## Architecture

```mermaid
graph TD
    Core["Taf.Playwright.CSharp.Core<br/>Configuration · Drivers · Elements<br/>Pages · Api · TestData · Reporting<br/>framework — never edited"]

    PO["Sample.PageObjects<br/>HomePage · LoginPage · ...<br/>your app's pages — yours to extend/replace"]
    APIC["Sample.ApiClients<br/>UserApiClient · ...<br/>your app's API clients — yours to extend/replace"]
    TDB["Sample.TestDataBuilders<br/>UserBuilder · ...<br/>Bogus-backed, implements IDataBuilder&lt;T&gt;"]

    E2E["E2ETests<br/>Features/ · Steps/ · Hooks/<br/>Reqnroll + Playwright — UI scenarios"]
    ApiT["ApiTests<br/>Features/ · Steps/ · Hooks/<br/>Reqnroll + HttpClient — API-only scenarios"]
    CoreT["Core.Tests<br/>LIFO order · self-healing resolution<br/>pure logic, no Reqnroll/browser"]

    Core --> PO
    Core --> APIC
    Core --> CoreT
    APIC --> TDB

    PO --> E2E
    APIC --> E2E
    TDB --> E2E
    APIC --> ApiT
    TDB --> ApiT
```

Reading top to bottom, from the foundation up: `Core` (the only project a buyer never edits) is used to build `Sample.*` (your app's Page Objects/API clients/data builders — yours to replace, extend, or add new siblings to, like a `ProductsPage` next to `HomePage`), which in turn is what the test projects at the bottom are built from. Every box's real contents are listed above. `Core` only ever gets *depended on*, never depended *from* — that's what makes everything above it safe to change freely.

### Design patterns, and why

| Pattern | Where | Why not the naive alternative |
|---|---|---|
| **Factory** | `Drivers/IBrowserContextFactory` | One browser/context/page per Reqnroll scenario, created through a factory registered scoped in DI — never a static `Page`/`Driver` field shared (and corrupted) across parallel scenarios |
| **Facade** | `Api/BaseApiClient` | Concrete clients (`UserApiClient`) expose entity-shaped methods (`CreateAsync`, `DeleteAsync`), not raw HTTP verbs — callers never touch `HttpClient` directly |
| **Component Object** | `Elements/UiElement` + `Button`/`TextInput`/`Dropdown`/`Checkbox`/`Text`/`Link` | Each element type owns exactly the actions relevant to it, all routed through one `ExecuteAsync` — no bare `ILocator` calls scattered through Page Objects |
| **Strategy** | Self-healing candidate resolution (`UiElement.ResolveAsync`) | An ordered list of locator strategies tried in sequence, instead of one brittle selector or an external AI-locator service — see [below](#how-self-healing-works) |
| **DI-scoped-per-scenario** | `TestDependencies.CreateServices()` (`[ScenarioDependencies]`) | No static mutable state anywhere in `Core` — the #1 anti-pattern this template exists to showcase *avoiding* |
| **LIFO registry** | `TestData/ITestDataRegistry` | Every entity created during a test registers its own teardown; cleanup pops in reverse order so dependents (e.g. an order) never outlive what they depend on (e.g. a user) |
| **Builder** | `TestData/IDataBuilder<T>` + `UserBuilder` | Bogus-backed fluent builders with sane random defaults and `With...()` overrides for the fields a specific test cares about |

---

## How self-healing works

Every `UiElement` (`src/Taf.Playwright.CSharp.Core/Elements/UiElement.cs`) is built from a **mandatory human-readable `description`** and an **ordered list of locator candidates** — not one fixed selector.

```mermaid
flowchart TD
    Start(["Element.ExecuteAsync(action)"]) --> Try["Try next locator candidate<br/>(WaitForAsync, short probe timeout)"]
    Try -->|resolves| First{"Was this<br/>the primary<br/>candidate?"}
    Try -->|TimeoutException / PlaywrightException| More{"More<br/>candidates?"}
    More -->|yes| Try
    More -->|no| Throw["throw ElementNotFoundException<br/>(description + every attempted selector)"]
    First -->|yes| Run["Run the real action"]
    First -->|no| Heal["Report a healing event<br/>(HealingReporter) — logged, not silent"]
    Heal --> Run
    Run --> Done(["Action completes"])
```

Concretely, in `src/Taf.Playwright.CSharp.Sample.PageObjects/HomePage.cs`:

```csharp
public Text LoggedInAsText => Text(
    "\"Logged in as <name>\" indicator in the header, shown after a successful login",
    Page.Locator("[data-qa='logged-in-as']"),                                          // primary — ships stale, on purpose, to prove the mechanism
    Page.Locator("ul.nav.navbar-nav li").Filter(new LocatorFilterOptions { HasText = "Logged in as" })); // fallback
```

The primary selector here was never shipped by the real site — every run falls through to the fallback, reports exactly one healing event, and the Allure report shows the warning without the test going red. That's the differentiator: **drift surfaces during a normal CI run**, instead of hiding until the last fallback also breaks.

`Configuration.SelfHealing.Enabled`/`.ProbeTimeoutMs` (in `appsettings*.json`) control this per environment — a stricter CI profile can set `Enabled=false` to fail fast on any drift instead of healing through it.

---

## Scenario lifecycle

```mermaid
sequenceDiagram
    participant Reqnroll
    participant TestDependencies as TestDependencies.CreateServices()
    participant Steps
    participant PageObjects as Page Objects / API Clients
    participant Hooks as ScenarioHooks.AfterScenario

    Reqnroll->>TestDependencies: [ScenarioDependencies] (per scenario)
    TestDependencies->>TestDependencies: bootstrap browser/page (sync),<br/>register as singleton instances
    TestDependencies-->>Reqnroll: IServiceCollection (settings, registry,<br/>healing reporter, page objects, api clients)
    Reqnroll->>Steps: resolve & run Given/When/Then
    Steps->>PageObjects: delegate 1-3 lines (no raw Playwright/HTTP)
    PageObjects-->>Steps: entities created register themselves<br/>with ITestDataRegistry (LIFO)
    Reqnroll->>Hooks: [AfterScenario] (always — pass or fail)
    Hooks->>Hooks: screenshot on failure (Allure)
    Hooks->>Hooks: attach healing report (Allure)
    Hooks->>PageObjects: testDataRegistry.CleanupAllAsync() — LIFO
    Hooks->>Hooks: dispose browser context factory
```

See `tests/Taf.Playwright.CSharp.E2ETests/Hooks/TestDependencies.cs` and `ScenarioHooks.cs` for the real code — including two documented, non-obvious Reqnroll+DI gotchas (binding classes resolve through Microsoft.Extensions.DependencyInjection directly, not Reqnroll's own container; scope teardown calls the synchronous `Dispose()`, which crashes on `IAsyncDisposable`-only services like Playwright's `IPage`).

---

## Adding a new test

```mermaid
flowchart LR
    A["New scenario needed"] --> B{"UI, API,<br/>or both?"}
    B -->|UI| C["Reuse or add a<br/>Page Object member<br/>(Sample.PageObjects)"]
    B -->|API| D["Reuse or add an<br/>API client method<br/>(Sample.ApiClients)"]
    B -->|both| C
    C --> E["Reuse or add a<br/>reusable-action step<br/>(Steps/, grouped by action)"]
    D --> E
    E --> F["Write/extend a .feature file<br/>(Features/&lt;Capability&gt;/)"]
    F --> G["dotnet test"]
```

Worked example, from the real `Login` feature:

1. **`.feature`** — `tests/Taf.Playwright.CSharp.E2ETests/Features/Login/Login.feature` describes the scenario in Gherkin.
2. **Steps**, grouped by reusable action, not by feature:
   - `AccountSteps.cs` — `"a new user account has been created via the API"` (reusable by any future scenario that needs a created account)
   - `LoginSteps.cs` — the login-specific `When`/`Then` steps, each delegating to a Page Object in a few lines
3. **Page Objects** — `HomePage.cs`/`LoginPage.cs`, each with a direct `UrlPath`, elements declared with a `description` and ordered locator candidates via `BasePage`'s factory methods (`Button`, `TextInput`, ...).
4. Run it: `dotnet test tests/Taf.Playwright.CSharp.E2ETests`.

Rules that don't bend (see `spec.md`'s Boundaries section for the full list): every `UiElement` needs a `description`; every entity you create via an API client registers its own LIFO cleanup; step definitions never call raw Playwright/HTTP APIs; every new Page Object gets a direct-navigation `UrlPath`.

---

## Using the AI agents

Seven Claude Code subagents live in `.claude/agents/` — committed to the repo, usable the moment you open it in Claude Code. Only `test-orchestrator` and `researcher-agent` can dispatch to other agents; the rest are focused leaf writers.

| Agent | Use it when... | Example prompt |
|---|---|---|
| `test-orchestrator` | You want a full test built and don't want to sequence the pieces yourself | *"Add a test that adds a product to the cart and checks out."* |
| `researcher-agent` | You have a live page URL and want to know if it's covered, or get a coverage review | *"Review https://automationexercise.com/products for test coverage."* |
| `test-plan-creator` | You need candidate test cases scoped out for review before anything gets built | *"Draft a test plan for the checkout page."* |
| `pageobject-creator` | A Page Object or element is missing | *"Add a ProductsPage with a search box and results list."* |
| `step-creator` | A Gherkin step has no matching binding | *"Add a step for adding the first search result to the cart."* |
| `feature-test-creator` | Steps and Page Objects already exist; you just need the `.feature` file | *"Write the .feature for the add-to-cart scenario using the existing steps."* |
| `bug-creator` | A test is failing or behaving unexpectedly and you want it investigated and documented | *"This test failed overnight — investigate and write it up."* |

```mermaid
graph TD
    User(["You"]) -->|"build/change a test"| Orchestrator["test-orchestrator"]
    User -->|"is this page covered?"| Researcher["researcher-agent"]

    Orchestrator -->|"needs a Page Object"| PO["pageobject-creator"]
    Orchestrator -->|"needs a step"| SC["step-creator"]
    Orchestrator -->|"wires it together, always last"| FT["feature-test-creator"]
    Orchestrator -->|"test is failing"| BC["bug-creator"]
    Orchestrator -->|"needs scoping first"| TPC["test-plan-creator"]

    Researcher -->|"browses via Playwright MCP,<br/>finds a coverage gap"| TPC
    TPC -->|"plan approved by a human"| Orchestrator
```

`researcher-agent`, `pageobject-creator`, `test-plan-creator`, and `bug-creator` use the **Playwright MCP** server declared in the committed `.mcp.json` — enable it in Claude Code and they can browse and inspect live pages instead of guessing at markup.

---

## Installing & running

```bash
# Clone, then from the repo root:

# Restore & build
dotnet build

# Install Playwright browsers (cross-platform, no PowerShell needed)
dotnet run --project tools/Taf.Playwright.CSharp.BrowserInstaller -- install --with-deps

# Run everything
dotnet test

# ...or just one project
dotnet test tests/Taf.Playwright.CSharp.E2ETests
dotnet test tests/Taf.Playwright.CSharp.ApiTests

# Format check
dotnet format

# Generate & view the Allure report (requires the Allure CLI)
allure generate allure-results -o allure-report --clean
allure open allure-report
```

**VSCode:** the Cucumber extension (`cucumberopen.cucumber-official`) is pre-configured via the committed `.vscode/settings.json` — open a `.feature` file and jump straight to its step binding. `.vscode/extensions.json` prompts you to install it (plus a Mermaid preview extension for the diagrams in this file, and the C# extension) when you first open the repo. Without a Mermaid extension, VSCode's built-in Markdown preview shows the raw code blocks instead of rendered diagrams — GitHub renders them natively either way.

**Claude Code agents:** open the repo in Claude Code and the seven agents in `.claude/agents/` are immediately available. Enable the Playwright MCP server (declared in `.mcp.json`) for `researcher-agent` and the other page-inspecting agents.

**Adapting this for your own app:** replace `Sample.PageObjects`, `Sample.ApiClients`, and `Sample.TestDataBuilders` with your own; point `appsettings.json`'s `WebBaseUrl`/`ApiBaseUrl` at your app; `Taf.Playwright.CSharp.Core` doesn't need to change.

**CI:** `.github/workflows/ci.yml` builds, installs Playwright's Chromium, runs the full solution's tests, and publishes the latest Allure report to GitHub Pages via GitHub's native Pages deployment on every push to `main` (raw `allure-results`/`.trx` are also uploaded as a downloadable Actions artifact on every run, pass or fail — each run's report replaces the previous one; there's no cross-run trend history). See the badges at the top of this file.

## License

[MIT](LICENSE)
