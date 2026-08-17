# Task List: Taf.Playwright.CSharp

Full detail per task. See `tasks/plan.md` for phase overview, checkpoints, and rationale.

---

## Phase 0: Foundation

### Task 1: Solution & project scaffolding

**Description:** Create the .NET 8 solution and all seven projects with correct references and NuGet packages, no logic yet — just a solution that builds.

**Acceptance criteria:**
- [x] `Taf.Playwright.CSharp.slnx` references: `Core`, `Sample.PageObjects`, `Sample.ApiClients`, `Sample.TestDataBuilders`, `E2ETests`, `ApiTests`, `Core.Tests` (SDK generated `.slnx`, the new XML solution format, not classic `.sln` — functionally equivalent, `dotnet` CLI treats it the same)
- [x] Project references match the dependency graph: Sample.* → Core; E2ETests → Sample.PageObjects + Sample.ApiClients + Sample.TestDataBuilders + Core; ApiTests → Sample.ApiClients + Sample.TestDataBuilders + Core; Core.Tests → Core
- [x] NuGet packages installed: Playwright, Reqnroll.NUnit, Reqnroll.Microsoft.Extensions.DependencyInjection, NUnit (via template), NUnit3TestAdapter (via template), Shouldly, Bogus, Allure.Reqnroll, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Configuration(+Json/Binder/EnvironmentVariables), Microsoft.Extensions.Http
- [x] Target framework is net8.0 across all projects (set once in `Directory.Build.props`), with `RollForward=LatestMajor` so it also runs in dev/CI environments where only a newer major runtime is installed (this machine only had .NET 10 installed — verified the roll-forward works before committing to net8.0)
- [x] ~~`Microsoft.Playwright.CLI` dotnet tool installed via local manifest~~ — **corrected during Task 3 verification**: this tool doesn't actually work (silently fails to find a project on every invocation, confirmed after digging into the actual failure — not just a config issue). Replaced with `tools/Taf.Playwright.CSharp.BrowserInstaller`, a tiny console app that calls `Microsoft.Playwright.Program.Main(args)` in-process (the same mechanism the generated `playwright.ps1` uses internally, minus the PowerShell dependency). Verified live: downloaded and installed Chromium successfully via `dotnet run --project tools/Taf.Playwright.CSharp.BrowserInstaller -- install chromium`. Tool manifest and `.config/` removed.

**Verification:**
- [x] `dotnet build` succeeds with zero warnings
- [x] `dotnet test` runs (0 tests, 0 errors, exit code 0)
- [x] Browser install verified end-to-end (real Chromium download + install via the console shim, not just a build check)

**Dependencies:** None

**Files touched:**
- `Taf.Playwright.CSharp.slnx`
- `src/*/​*.csproj` (4 projects)
- `tests/*/​*.csproj` (3 projects)
- `tools/Taf.Playwright.CSharp.BrowserInstaller/` (added — see correction above)

**Estimated scope:** Medium

---

### Task 2: Configuration layer

**Description:** Strongly-typed settings (base URLs, self-healing options) loaded from `appsettings.{Environment}.json` with env-var override, plus a DI registration extension method used by both test projects.

**Acceptance criteria:**
- [x] `TafSettings` exposes `WebBaseUrl`, `ApiBaseUrl`, `SelfHealing.Enabled`, `SelfHealing.ProbeTimeoutMs`
- [x] `appsettings.json` + `appsettings.Development.json` present in both test projects, values point at automationexercise.com (Development overrides `ProbeTimeoutMs` to 5000ms for easier local/manual debugging)
- [x] `IServiceCollection.AddTafConfiguration(...)` extension binds config and registers `TafSettings` as a singleton for injection
- [x] `TafConfigurationFactory.Build(basePath, environmentName)` layers appsettings.json < appsettings.{env}.json < `TAF_`-prefixed env vars (not in the original task description, but needed so both test projects build `IConfiguration` the same way rather than duplicating `ConfigurationBuilder` setup)

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Manual check: throwaway NUnit test (written temp appsettings.json to a temp dir, set `TAF_WebBaseUrl` env var, called the real `TafConfigurationFactory.Build`) confirmed env-var override wins over the JSON default — passed, then deleted before moving on

**Dependencies:** Task 1

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Configuration/TafSettings.cs`
- `src/Taf.Playwright.CSharp.Core/Configuration/TafConfigurationFactory.cs`
- `src/Taf.Playwright.CSharp.Core/Configuration/ServiceCollectionExtensions.cs`
- `tests/Taf.Playwright.CSharp.E2ETests/appsettings.json`, `appsettings.Development.json` (+ `.csproj` copy-to-output wiring)
- `tests/Taf.Playwright.CSharp.ApiTests/appsettings.json`, `appsettings.Development.json` (+ `.csproj` copy-to-output wiring)

**Estimated scope:** Small

---

## Phase 1: Core Framework Primitives

### Task 3: `UiElement` base + self-healing resolution

**Description:** The base class every concrete element type derives from: mandatory `description`, ordered `locatorCandidates`, `ExecuteAsync` that probes each candidate in order, logs/reports healing on a non-primary success, and throws a description-rich `ElementNotFoundException` if all candidates fail.

**Acceptance criteria:**
- [x] Constructor signature is `UiElement(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)` — `description` is required, not optional. **Deviation from the original `(description, params candidates)` signature**: the reporter and timeout are explicit constructor params, not ambient/static, so elements stay DI-clean; `BasePage` (Task 5) will expose small factory methods (e.g. `Button(description, candidates)`) that supply them, so Page Object code still reads like the spec's original example
- [x] `ExecuteAsync`/`ExecuteAsync<T>` try candidates in order with a configurable per-candidate probe timeout
- [x] A non-primary-candidate success calls into `IHealingReporter.ReportHealed` and does not throw
- [x] All-candidates-fail throws `ElementNotFoundException` whose message includes the description and every attempted selector
- [x] `HealingReporter` (in-memory, `ConcurrentQueue`-backed) exists; full Allure attachment wiring is still deferred to Task 8

**Verification:**
- [x] `dotnet build` succeeds
- [x] Real-browser unit tests (Chromium, launched in `Core.Tests`) — 3/3 passing: fallback-candidate success reports exactly one healing event with the right candidate index; primary-candidate success reports none; all-candidates-failing throws `ElementNotFoundException` containing the description and both attempted selectors
- [x] **Bug found and fixed via these tests**: `Locator.WaitForAsync`'s timeout throws plain `System.TimeoutException`, not `Microsoft.Playwright.PlaywrightException` — the original `catch (PlaywrightException)` never caught it, so a failing primary candidate crashed instead of falling back. Fixed to catch `TimeoutException or PlaywrightException`.
- [x] Empirically confirmed `ILocator.ToString()` produces genuinely readable output (e.g. `Locator@internal:testid=[data-testid="login-btn"]`), validating the error-message design before building on top of it

**Dependencies:** Task 2

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Elements/UiElement.cs`
- `src/Taf.Playwright.CSharp.Core/Elements/ElementNotFoundException.cs`
- `src/Taf.Playwright.CSharp.Core/Reporting/HealingEvent.cs`, `IHealingReporter.cs`, `HealingReporter.cs`
- `tests/Taf.Playwright.CSharp.Core.Tests/SelfHealingElementTests.cs` (self-healing half of Task 8b, done now while directly relevant; LIFO half still pending Task 7)

**Estimated scope:** Medium

---

### Task 4: Concrete element types

**Description:** `Button`, `TextInput`, `Dropdown`, `Checkbox`, `Text`, `Link` — thin subclasses of `UiElement` exposing the actions relevant to each control, all routed through `ExecuteAsync`.

**Acceptance criteria:**
- [x] Each type has the control-appropriate action methods: `Button.ClickAsync()`; `TextInput.FillAsync(string)`/`ClearAsync()`/`GetValueAsync()`; `Dropdown.SelectByTextAsync(string)`/`GetSelectedTextAsync()`; `Checkbox.CheckAsync()`/`UncheckAsync()`/`IsCheckedAsync()`; `Text.GetTextAsync()`; `Link.ClickAsync()`/`GetHrefAsync()`
- [x] No element type calls `Locator`/Playwright APIs directly outside `ExecuteAsync`
- [x] All six share the same constructor shape as `UiElement` (`description, healingReporter, probeTimeoutMs, params candidates`)

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] `dotnet format --verify-no-changes` clean

**Dependencies:** Task 3

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Elements/Button.cs`, `TextInput.cs`, `Dropdown.cs`, `Checkbox.cs`, `Text.cs`, `Link.cs`

**Estimated scope:** Medium

---

### Task 5: `BasePage` + browser/context factory

**Description:** `BasePage` exposes `UrlPath` and `NavigateTo()`/`WaitForLoadedAsync()`; a Factory-pattern browser/context provider is registered in DI scoped per Reqnroll scenario (no static `IPage`).

**Acceptance criteria:**
- [x] `BasePage` constructor takes `IPage` (injected, not static) + exposes abstract `UrlPath`
- [x] `NavigateToAsync()` (Async-suffix, per the Code Style rule) composes `WebBaseUrl` (Task 2) + `UrlPath` and calls `IPage.GotoAsync`, then `WaitForLoadedAsync()` (virtual/overridable) — ~~network-idle by default~~ **amended during Task 11**: `LoadState.NetworkIdle` was found to hang/timeout on the real demo site (persistent third-party analytics/consent-SDK traffic never fully quiesces — a known real-world Playwright gotcha), confirmed live with a 30s timeout. Default changed to `LoadState.Load`. Also added a `DismissOverlaysAsync()` no-op hook (called after `WaitForLoadedAsync`) for site-specific overlay dismissal, deliberately implemented only in `Sample.PageObjects`, not `Core`
- [x] `IBrowserContextFactory` (`PlaywrightBrowserContextFactory`) creates one browser/context/page per scenario, registered scoped in DI via `AddTafBrowserDriver()`; implements `IAsyncDisposable` so ending the DI scope tears the browser down — no explicit hook cleanup code needed. **Amended during Task 12**: `IBrowserContextFactory` itself now extends `IAsyncDisposable` (not just the concrete class) — callers need to dispose it without a downcast, and in the Reqnroll+MS.DI setup it turned out disposal has to happen explicitly (see Task 12's bug #2), not via automatic DI-scope teardown as originally assumed here. `PlaywrightBrowserContextFactory` also gained a synchronous `Dispose()` bridging to `DisposeAsync()`, for the same reason.
- [x] No static `Page`/`Driver` field anywhere in `Core` (grepped to confirm)
- [x] `BasePage` also exposes element factory methods (`Button`, `TextInput`, `Dropdown`, `Checkbox`, `Text`, `Link`) that supply the healing reporter + probe timeout, per the design note added to `spec.md` during Task 3
- [x] Minor addition: `TafSettings.Headless` (default `true`), overridden to `false` in `appsettings.Development.json` for local debugging visibility — same "easier local debugging" theme as the Development probe-timeout override from Task 2

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] `dotnet format --verify-no-changes` clean
- [x] Real-browser throwaway check: launched via `PlaywrightBrowserContextFactory`, navigated a minimal `BasePage` subclass to `https://automationexercise.com/`, confirmed the composed URL loaded and a `Text` element (built via `BasePage`'s factory method) read real page content — passed, then deleted

**Dependencies:** Task 2

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Pages/BasePage.cs`
- `src/Taf.Playwright.CSharp.Core/Drivers/IBrowserContextFactory.cs`, `PlaywrightBrowserContextFactory.cs`, `ServiceCollectionExtensions.cs`
- `src/Taf.Playwright.CSharp.Core/Configuration/TafSettings.cs` (added `Headless`)
- `tests/Taf.Playwright.CSharp.E2ETests/appsettings.Development.json` (added `"Headless": false`)

**Estimated scope:** Medium

---

### Task 6: `BaseApiClient`

**Description:** Facade over `HttpClient`/`IHttpClientFactory` that concrete Sample API clients build on — typed request/response helpers, base-URL resolution from config.

**Acceptance criteria:**
- [x] `BaseApiClient` exposes typed `GetAsync<T>`, `PostAsync<T>`, `DeleteAsync` helpers (protected — concrete clients expose entity-shaped methods on top, e.g. `GetProductsAsync()`, not raw HTTP verbs)
- [x] Base URL comes from `TafSettings.ApiBaseUrl` (Task 2), never hardcoded
- [x] Registered via `IHttpClientFactory` in DI (`AddTafApiClient<TClient>()` typed-client registration), not `new HttpClient()`
- [x] `IApiEndpoint<T>` contract added (`CreateAsync`/`DeleteAsync`) — concrete entity API clients (Task 10) can implement it so `ITestDataRegistry` (Task 7) registers cleanup generically

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Real-API throwaway check: built a `ServiceCollection` with `AddTafApiClient<T>()`, hit the real `automationexercise.com/api/productsList` endpoint end-to-end through the typed-client/`IHttpClientFactory` pipeline — deserialized 34 real products correctly (also confirmed .NET's default JSON deserialization handles PascalCase-DTO-vs-lowercase-JSON without extra config) — passed, then deleted

**Amendment (discovered while starting Task 10, via `curl` + a real `HttpClient` throwaway check against `createAccount`/`deleteAccount`):**
- automationexercise.com's account endpoints require `application/x-www-form-urlencoded`, not JSON — added `PostFormAsync<T>` and `DeleteFormAsync<T>` (form-bodied DELETE, non-standard HTTP but what this API requires) alongside the original JSON-based `PostAsync<T>`/`DeleteAsync`, rather than replacing them, since JSON is still the more common case for a buyer's own API
- **The API always returns HTTP 200 regardless of business outcome** — a duplicate-email failure comes back as HTTP 200 with body `{"responseCode": 400, "message": "Email already exists!"}`. Confirmed live with a real duplicate-registration call. `EnsureSuccessStatusCode()` correctly stays in `BaseApiClient` for genuine transport failures, but business-level success/failure (the JSON body's `responseCode`) has to be validated by the concrete client (Task 10) — not something `BaseApiClient` can generalize, since not every API embeds a `responseCode` field
- Also confirmed `ReadFromJsonAsync<T>()` works fine despite the API's `text/html` content-type on JSON responses — no workaround needed

**Dependencies:** Task 2

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Api/BaseApiClient.cs`
- `src/Taf.Playwright.CSharp.Core/Api/IApiEndpoint.cs`
- `src/Taf.Playwright.CSharp.Core/Api/ServiceCollectionExtensions.cs`

**Estimated scope:** Small

---

### Task 7: `ITestDataRegistry` + `IDataBuilder<T>`

**Description:** The LIFO cleanup stack every created test entity registers onto, plus the contract concrete data builders (Task 9) implement.

**Acceptance criteria:**
- [x] `ITestDataRegistry.Register(Func<Task> cleanupAction)` pushes onto an internal stack
- [x] `ITestDataRegistry.CleanupAllAsync()` pops and executes in strict LIFO order, continues past individual cleanup failures (collects them, still runs every remaining action, then throws one `AggregateException` at the end — failures are surfaced, never silently swallowed, but never abort the rest of the teardown)
- [x] Registered scoped-per-scenario in DI (`AddTafTestDataRegistry()`)
- [x] `IDataBuilder<T>` contract: `Build()` returns `T` — fluent `With...()` overrides are implementer-specific, not part of the interface

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Covered by Task 8b's LIFO-order unit tests (written immediately after, see below) — all passing

**Dependencies:** Task 2

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/TestData/ITestDataRegistry.cs`, `TestDataRegistry.cs`, `IDataBuilder.cs`, `ServiceCollectionExtensions.cs`

**Estimated scope:** Small

---

### Task 8: Allure reporting helpers

**Description:** Step-wrapping and attachment helpers (screenshots, HTTP request/response, Playwright trace) used by hooks and `UiElement.ExecuteAsync`; wires `HealingReporter`'s collected events into an Allure attachment per run.

**Acceptance criteria:**
- [x] Helper (`AllureReportingHelper.StepAsync`) wraps an action as an Allure step named from an element's `description` — and **`UiElement.ExecuteAsync`/`ExecuteAsync<T>` now route through it directly** (architectural choice, not oversight: `Core` takes a direct dependency on `Allure.Net.Commons` rather than introducing an `IStepReporter` abstraction, since this template has exactly one reporting backend and an abstraction with a single implementation is premature indirection)
- [x] Helpers to attach screenshot (`AttachScreenshot`), HTTP req/resp (`AttachHttpExchange`), and Playwright trace (`AttachTrace`) — ready for Hooks (Task 12) to call on failure
- [x] `HealingReporter` events render as a warning-level Allure attachment (`AttachHealingReport`) — one `.txt` attachment per call, skipped entirely when there are zero events

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] **Verified empirically before committing to the design**: confirmed `AllureApi.Step`/`AddAttachment` are safe no-ops outside an active Allure/Reqnroll context — otherwise wiring `UiElement.ExecuteAsync` through it directly could have silently broken `Core.Tests`' unit tests (which don't set up Allure at all)
- [x] Re-ran the full `Core.Tests` suite after wiring `ExecuteAsync` through the Allure step wrapper — still 6/6 green, confirming exception propagation (`ElementNotFoundException`) and healing-event reporting both survive the wrap
- [x] Throwaway check: `AttachHealingReport` with real `HealingEvent`s, and with zero events (no-op path) — both pass, then deleted

**Dependencies:** Task 3

**Files touched:**
- `src/Taf.Playwright.CSharp.Core/Reporting/AllureReportingHelper.cs`
- `src/Taf.Playwright.CSharp.Core/Elements/UiElement.cs` (`ExecuteAsync`/`ExecuteAsync<T>` now wrap via `AllureReportingHelper.StepAsync`)

**Estimated scope:** Medium

---

### Task 8b: `Core.Tests` — LIFO and self-healing unit tests

**Description:** NUnit tests proving the two pure-logic differentiators work in isolation, before they're exercised (more slowly, and more indirectly) by the BDD slices.

**Deviation from "browser-free":** the LIFO tests are browser-free as planned, but the self-healing tests deliberately launch a real headless Chromium instead of mocking `ILocator` — Playwright's locator types aren't practical to mock faithfully, and a real browser is what actually caught the `System.TimeoutException` vs `PlaywrightException` bug (Task 3). Trustworthiness won out over speed; the whole suite still runs in ~2-3s.

**Acceptance criteria:**
- [x] Test: registering 3 cleanup actions and calling `CleanupAllAsync()` executes them in reverse (LIFO) order
- [x] Test: a cleanup action throwing doesn't prevent the remaining actions from running (+ extra test: zero registered actions completes without error)
- [x] Test: `UiElement.ExecuteAsync` with a failing primary + working fallback candidate succeeds and raises a healing event
- [x] Test: `UiElement.ExecuteAsync` with all candidates failing throws `ElementNotFoundException` containing the description and all attempted selectors (+ extra test: primary-candidate success raises zero healing events)

**Verification:**
- [x] `dotnet test tests/Taf.Playwright.CSharp.Core.Tests` — 6/6 green

**Dependencies:** Tasks 3, 7

**Files touched:**
- `tests/Taf.Playwright.CSharp.Core.Tests/TestDataRegistryTests.cs`
- `tests/Taf.Playwright.CSharp.Core.Tests/SelfHealingElementTests.cs`

**Estimated scope:** Small

---

## Phase 2: E2E Vertical Slice (Registration flow)

### Task 9: `UserBuilder`

**Description:** Bogus-backed implementation of `IDataBuilder<User>` for the demo site's registration payload, with fluent overrides for test-specific fields.

**Acceptance criteria:**
- [x] `UserBuilder.Build()` returns a fully-populated, valid `User` via Bogus defaults
- [x] `WithEmail(string)` fluent override demonstrated
- [x] **Architecture decision**: `User` lives in `Sample.ApiClients` (it's the wire contract for `createAccount`/`deleteAccount`), and `Sample.TestDataBuilders` takes a new project reference to `Sample.ApiClients` to build it — not in `spec.md`'s original tree, which implied `User.cs` living alongside the builder itself
- [x] Country is a curated fixed list (India, United States, Canada, Australia, Israel, New Zealand, Singapore) rather than Bogus-generated — automationexercise.com's registration dropdown only accepts specific values; a random Bogus country would break the eventual UI flow (Task 11/12)

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Real throwaway check (run from `ApiTests`, which already references `Sample.TestDataBuilders`): two consecutive `Build()` calls produced different realistic emails/names/addresses; `WithEmail` override respected; `BirthDate`/`BirthMonth` in valid ranges — passed, then deleted

**Dependencies:** Task 7

**Files touched:**
- `src/Taf.Playwright.CSharp.Sample.TestDataBuilders/UserBuilder.cs`
- `src/Taf.Playwright.CSharp.Sample.ApiClients/User.cs`

**Estimated scope:** Small

---

### Task 10: `UserApiClient`

**Description:** Concrete API client for automationexercise.com's account endpoints, built on `BaseApiClient`; creation registers the new user with `ITestDataRegistry` for LIFO teardown.

**Acceptance criteria:**
- [x] `CreateAsync(User)` posts to the real create-account endpoint (form-urlencoded, via the `PostFormAsync<T>` added to `BaseApiClient` this task) and registers a matching `DeleteAsync` cleanup with `ITestDataRegistry`
- [x] `DeleteAsync(User)` calls the real delete-account endpoint (`DeleteFormAsync<T>`, also added this task)
- [x] `UserApiClient` implements `IApiEndpoint<User>` (Task 6's contract)
- [x] Both methods validate the JSON body's `responseCode` (201 for create, 200 for delete) and throw a descriptive `InvalidOperationException` on mismatch — required because this API always returns HTTP 200 regardless of business outcome (see Task 6's amendment)

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Real end-to-end check: built a full DI container (`TafSettings` + `AddTafTestDataRegistry` + `AddTafApiClient<UserApiClient>`), created a real account via `CreateAsync`, confirmed via `getUserDetailByEmail` it exists (responseCode 200), ran `registry.CleanupAllAsync()`, confirmed the same lookup now returns responseCode 404 — the account was genuinely deleted, not just "no exception thrown" — passed, then deleted

**Dependencies:** Tasks 6, 7, 9

**Files touched:**
- `src/Taf.Playwright.CSharp.Sample.ApiClients/UserApiClient.cs`
- `src/Taf.Playwright.CSharp.Core/Api/BaseApiClient.cs` (amended — see Task 6)

**Estimated scope:** Small

---

### Task 11: Sample Page Objects (registration flow)

**Description:** `HomePage`, `LoginPage` — each with `UrlPath` for direct navigation, elements declared with `description` + locator candidates. One element intentionally ships with a stale primary locator + working fallback to prove self-healing end-to-end.

**Scope change from the original description — flagging explicitly:** dropped `SignupLoginPage`/`AccountCreatedPage` (the elaborate 18-field multi-step registration form) in favor of `HomePage` + `LoginPage` only. Reasoning: the spec's success criteria describes the vertical slice as "entity created via API client → ... → used in a UI scenario", which is the standard "API for setup, UI for the behavior under test" pattern — `UserApiClient.CreateAsync` (Task 10) already creates the account, so the UI's job is to prove that account can **log in**, not to re-create it a second way through the registration form. Building the full registration-form Page Object would mean ~18 elements no scenario exercises — YAGNI. `LoginPage` still models both the login form and the adjacent "New User Signup!" mini-form (they're on the same real page), so the signup fields exist for a future scenario without extra Page Object surface.

**Two real bugs/gaps found and fixed while building this, both via live inspection with a real browser (not assumed from memory):**
1. **`BasePage.WaitForLoadedAsync()`'s `LoadState.NetworkIdle` default hangs/times out on this real site** — confirmed live (30s timeout after the login-page navigation, root cause: persistent third-party analytics/consent-SDK traffic that never fully quiesces, a widely-known real-world Playwright anti-pattern). Changed the **Task 5** default to `LoadState.Load`, documented as overridable per-page.
2. **automationexercise.com shows a Funding Choices cookie-consent overlay that blocks all clicks** until dismissed (confirmed live: `ClickAsync` retried ~20 times over the full timeout before failing, blocked by `.fc-consent-root`). This is site-specific, so it does **not** live in `Core.BasePage` — added a new `AutomationExercisePageBase` intermediate class in `Sample.PageObjects` that overrides a new no-op `BasePage.DismissOverlaysAsync()` hook. `HomePage`/`LoginPage` both derive from it. A buyer replacing `Sample.PageObjects` for their own app starts with zero automationexercise-specific baggage.

**Acceptance criteria:**
- [x] Every element on these pages has a non-empty, specific `description` (no "button1"-style placeholders)
- [x] Each page's `UrlPath` allows navigating directly, not only via click-chains from another page
- [x] Exactly one element (`HomePage.LoggedInAsText`) has a deliberately broken primary candidate (`[data-qa='logged-in-as']`, which the real page never shipped) + a real working fallback (text-filtered nav `<li>` lookup), called out with a comment explaining it's intentional

**Verification:**
- [x] `dotnet build` succeeds (0 warnings, 0 errors)
- [x] Real end-to-end check (see Task 12 for the version that stays in the repo as the actual feature): full DI-wired flow — Bogus user → `UserApiClient.CreateAsync` → direct-navigate to `LoginPage` → cookie consent auto-dismissed → fill + submit real login form → land on `HomePage` → `LoggedInAsText.GetTextAsync()` returns the real name → **exactly 1 healing event recorded**, with the expected description → `registry.CleanupAllAsync()` — passed, then deleted

**Dependencies:** Tasks 4, 5

**Files touched:**
- `src/Taf.Playwright.CSharp.Sample.PageObjects/AutomationExercisePageBase.cs`, `HomePage.cs`, `LoginPage.cs`
- `src/Taf.Playwright.CSharp.Core/Pages/BasePage.cs` (amended — `WaitForLoadedAsync` default + new `DismissOverlaysAsync` hook)

**Estimated scope:** Medium

---

### Task 12: E2E feature + steps + hooks

**Description:** The full vertical-slice story end to end: Bogus-built user → created via `UserApiClient` (registered for cleanup) → used to log in through the real UI → torn down LIFO in an `AfterScenario` hook. Filed under `Features/Login/`, not `Features/Registration/` — see Task 11's scope-change note for why (API creates, UI proves login works).

**Two real, non-obvious framework bugs found and fixed while wiring this — both only surfaced by actually running the full Reqnroll pipeline, not by inspecting the code:**

1. **Binding classes (steps/hooks) are resolved directly through the Microsoft.Extensions.DependencyInjection container by the Reqnroll DI plugin — not through Reqnroll's own BoDi container.** First attempt registered `IPage` into BoDi via `IObjectContainer.RegisterInstanceAs` inside a `[BeforeScenario]` hook, reasoning that BoDi could auto-construct `LoginPage`/`HomePage` the way it auto-constructs unregistered concrete types. It can't, for MS.DI-resolved binding classes: `LoginSteps` (which constructor-injects `LoginPage`) failed with `Unable to resolve service for type 'LoginPage'` because MS.DI has no visibility into BoDi's registrations. Fix: `LoginPage`/`HomePage` must be registered directly in the same `[ScenarioDependencies]` `IServiceCollection`.
2. **The Reqnroll+MS.DI plugin's scope teardown calls the *synchronous* `Dispose()`** on every scoped service, which throws `InvalidOperationException` for any type that only implements `IAsyncDisposable` — confirmed live for Playwright's own `IPage` (`'Microsoft.Playwright.Core.Page' type only implements IAsyncDisposable`). Since `IPage` is a type this template doesn't control, it can't be given a synchronous `Dispose()`. Fix: bootstrap the browser/page **synchronously** inside `[ScenarioDependencies]` itself (the one place blocking on the async `CreatePageAsync()` is unavoidable and safe — no captured `SynchronizationContext` in a test host) and register both as **pre-built singleton instances**, not factories — `AddSingleton(instance)` does not hand disposal ownership to the container, unlike a factory registration. Both are disposed explicitly instead, in `ScenarioHooks.AfterScenario`. `IBrowserContextFactory` was widened to extend `IAsyncDisposable` directly (Task 5 amendment) so `ScenarioHooks` can dispose it without a downcast.

**Acceptance criteria:**
- [x] `.feature` file under `Features/Login/` describes the scenario in Gherkin
- [x] Step definitions are grouped by reusable action: `AccountSteps` (account lifecycle — reusable by any future scenario needing a created account, not just login) and `LoginSteps`, each delegating to a Page Object method in a few lines
- [x] `Hooks` wire: browser/page creation (bootstrapped in `TestDependencies.CreateServices`, per the bug above), Allure attachment on failure (screenshot) and always (healing report), `ITestDataRegistry.CleanupAllAsync()` in `AfterScenario` regardless of pass/fail

**Verification:**
- [x] `dotnet test tests/Taf.Playwright.CSharp.E2ETests` — scenario passes against the live demo site, run twice consecutively to confirm it's stable, not a fluke
- [x] Allure results (`allure-results/*.json` + attachment files) inspected directly: confirmed the `ScenarioHooks.AfterScenario` fixture carries a "Self-Healing Report" attachment on both runs, with the exact expected content: `⚠ Healed: "\"Logged in as <name>\" indicator..." (GetTextAsync) — primary locator failed, resolved via candidate #1 (...)`
- [x] Full solution re-run after this task: `Core.Tests` 6/6, `E2ETests` 1/1, `ApiTests` 0 (expected — Task 14 not started yet) — nothing regressed

**Dependencies:** Tasks 8, 10, 11

**Files touched:**
- `tests/Taf.Playwright.CSharp.E2ETests/Features/Login/Login.feature`
- `tests/Taf.Playwright.CSharp.E2ETests/Steps/AccountSteps.cs`, `LoginSteps.cs`
- `tests/Taf.Playwright.CSharp.E2ETests/Hooks/TestDependencies.cs`, `ScenarioHooks.cs`
- `src/Taf.Playwright.CSharp.Core/Drivers/IBrowserContextFactory.cs` (widened to extend `IAsyncDisposable`)

**Estimated scope:** Medium

---

## Phase 3: API-Only Vertical Slice

### Task 13: Extend `Sample.ApiClients` for a pure-API flow

**Description:** Add whatever's needed for a standalone API scenario (e.g. create account → GET/verify account details → delete), reusing `UserApiClient` where possible.

**Acceptance criteria:**
- [ ] A `GetAsync`/verify method exists on `UserApiClient` (or a new client) sufficient for an assert-only API scenario

**Verification:**
- [ ] `dotnet build` succeeds

**Dependencies:** Task 10

**Files likely touched:**
- `src/Taf.Playwright.CSharp.Sample.ApiClients/UserApiClient.cs` (extended)

**Estimated scope:** Small

---

### Task 14: API feature + steps + hooks

**Description:** A pure-API Reqnroll scenario — no browser — proving the framework's API-testing path independent of the E2E path.

**Acceptance criteria:**
- [ ] `.feature` file describes a create → verify → (LIFO) delete flow
- [ ] Step defs delegate to `Sample.ApiClients`, no direct `HttpClient` use in step files
- [ ] Hooks trigger `ITestDataRegistry.CleanupAllAsync()` in `AfterScenario`

**Verification:**
- [ ] `dotnet test tests/Taf.Playwright.CSharp.ApiTests` — scenario passes
- [ ] Allure shows the HTTP request/response attachment for the scenario

**Dependencies:** Tasks 8, 13

**Files likely touched:**
- `tests/Taf.Playwright.CSharp.ApiTests/Features/Account/Account.feature`
- `tests/Taf.Playwright.CSharp.ApiTests/Steps/AccountSteps.cs`
- `tests/Taf.Playwright.CSharp.ApiTests/Hooks/ScenarioHooks.cs`

**Estimated scope:** Small

---

## Phase 4: Reporting & CI/CD

### Task 15: Allure adapter wiring

**Description:** Confirm and finalize the Reqnroll↔Allure adapter setup for both test projects so `allure-results` are produced consistently — done early per the plan's risk-retirement rationale.

**Finding, verified live (not assumed):** no `allureConfig.json` is needed — `Allure.Reqnroll`/`Allure.Net.Commons` emits `allure-results/` under each test project's `bin/<Configuration>/net8.0/` by default with zero extra config. Confirmed for both Debug and Release builds, and confirmed `allure generate <collected-results> -o <out> --clean` produces a valid browsable report from the collected output. `ApiTests` currently has 0 scenarios (Phase 3 not started), so only the E2E scenario was actually visible in the generated report — the second acceptance criterion below is only partially exercised until Phase 3 adds API scenarios.

**Acceptance criteria:**
- [x] Both test projects emit `allure-results` on `dotnet test` (verified: default output path, no config file required)
- [x] `allure generate`/`allure open` produces a browsable report locally — with the E2E scenario visible (API scenario still pending Phase 3)

**Verification:**
- [x] Manual check: collected `allure-results` from a live `dotnet test` run, ran `allure generate ... --clean`, inspected the generated `index.html`/report output — valid

**Dependencies:** Tasks 12, 14 (14 still pending — see note above)

**Files touched:**
- None — the default wiring already works; no `allureConfig.json` was needed

**Estimated scope:** Small

---

### Task 16: GitHub Actions workflow

**Description:** CI that builds, installs Playwright browsers, runs the solution's tests, generates the Allure report, and publishes it to GitHub Pages.

**Acceptance criteria:**
- [x] Workflow triggers on push to `main`, on PRs targeting `main`, and manually (`workflow_dispatch`)
- [x] Steps: checkout → setup .NET 8 (+ NuGet cache) → restore/build (Release) → install Playwright's Chromium (`--with-deps`, via the existing `BrowserInstaller` tool) → `dotnet test` across the whole solution → collect `allure-results` from every test project → upload raw results/`.trx` as a build artifact (always, pass or fail) → install the Allure CLI (`npm i -g allure-commandline`) → `allure generate` → publish via a second job using `actions/upload-pages-artifact` + `actions/deploy-pages` (main-branch pushes only)
- [x] **First attempt failed on the real first push, fixed live:** `peaceiris/actions-gh-pages` + `simple-elf/allure-report-action` (branch-based, cross-run history) hit `error: src refspec gh-pages does not match any` — its `git checkout --orphan gh-pages` didn't stick before the commit (landed on `master` instead), for reasons not worth chasing inside a third-party action. Replaced with GitHub's native Pages deployment (no branch/git manipulation at all); confirmed the repo's Pages source via `gh api -X POST .../pages -f build_type=workflow`. Trade-off: no more cross-run trend history, just the latest run's report — acceptable for a template where "does the report reliably publish" matters more than trend charts.
- [x] README badges (CI status + Allure report link) added, pointing at the live GitHub repo

**Verification:**
- [x] Every step's underlying command verified locally first (Release build, the exact `dotnet test` invocation with its logger args, the `find`-based results-collection command, and `allure generate` against the collected output) before being committed to the workflow — not just written and hoped to work
- [x] A real push shows a green Actions run with a working Pages link — confirmed at https://vladyslavkostin.github.io/taf-playwright-csharp/ (HTTP 200) after fixing the Allure/Pages publishing approach (see note above)

**Dependencies:** Task 15

**Files touched:**
- `.github/workflows/ci.yml`
- `README.md` (CI/Allure badges, CI note in Installing & running)

**Estimated scope:** Medium

---

### Task 17: Azure Pipelines YAML

**Description:** Equivalent pipeline for Azure DevOps — build, test, publish Allure as a pipeline artifact. Cannot be live-executed without a real ADO org (accepted limitation, see Risks).

**Acceptance criteria:**
- [ ] YAML mirrors the GitHub Actions steps (build, Playwright install, test both projects, generate Allure, publish artifact)
- [ ] YAML passes schema validation

**Verification:**
- [ ] `az pipelines validate` (if available) or manual review against Azure Pipelines YAML schema

**Dependencies:** Task 15

**Files likely touched:**
- `azure-pipelines.yml`

**Estimated scope:** Small

---

## Phase 5: Claude Code Agents

**Revised before any agent was built:** replaces the original 4-agent design (Tasks 18–21 below were `e2e-test-writer`/`api-test-writer`/`test-fixer`/`test-orchestrator`) with a more granular 7-agent design, per explicit user request. `test-fixer`'s diagnostic role (check the healing report before assuming a real bug) is folded into `bug-creator` — which writes a report, not a patch. Only `test-orchestrator` and `researcher-agent` carry the `Task` tool; every other agent is a leaf writer with no dispatch power. Two supporting pieces landed alongside this phase: a committed `.mcp.json` (official Playwright MCP server) so the MCP-using agents work without extra setup, and `.vscode/settings.json` (Cucumber extension `cucumber.features`/`cucumber.glue` config) for step-to-binding navigation — previously impossible because `.vscode/` was fully gitignored.

### Task 18: `pageobject-creator.md`

**Description:** Agent that creates/extends `Sample.PageObjects` classes — elements via `BasePage`'s factory methods, `UrlPath`, DI registration — following every framework convention read directly from `HomePage.cs`/`LoginPage.cs`/`AutomationExercisePageBase.cs`.

**Acceptance criteria:**
- [x] Frontmatter grants Playwright MCP (navigate/snapshot/click/close) + file read/write/edit tools
- [x] Instructions require: mandatory non-empty element `description`, factory-method-only element construction (no `new Button(...)`, no raw `Page.Locator` outside a factory call), ordered locator candidates (primary first, fallbacks after), direct-`UrlPath` navigation, DI registration reminder in `TestDependencies.CreateServices()`
- [x] Explicitly out of scope: step definitions, `.feature` files, and any edit to `Taf.Playwright.CSharp.Core`

**Verification:**
- [ ] Manual: invoke the agent with a sample request needing a new Page Object member, confirm generated code compiles and follows conventions

**Dependencies:** Task 12 (needs real Page Object conventions to reference)

**Files touched:**
- `.claude/agents/pageobject-creator.md`

**Estimated scope:** Small

---

### Task 19: `step-creator.md`

**Description:** Agent that creates/extends step-definition classes under `Steps/`, grouped by reusable action (matching `AccountSteps.cs`/`LoginSteps.cs`'s convention), delegating only to Page Objects/API clients.

**Acceptance criteria:**
- [x] Frontmatter grants file read/write/edit tools (no Playwright MCP — steps don't inspect live pages directly)
- [x] Instructions require: action-grouped classes (not per-feature), no raw Playwright/HTTP calls inside a step, `ScenarioContext` for cross-step state, Shouldly assertions, step attribute text matching the `.feature` file's Gherkin line exactly
- [x] Explicitly out of scope: `.feature` files and Page Objects

**Verification:**
- [ ] Manual: invoke with a sample request for a new reusable step, confirm it's added to (or correctly creates) an action-grouped class and compiles

**Dependencies:** Task 12

**Files touched:**
- `.claude/agents/step-creator.md`

**Estimated scope:** Small

---

### Task 20: `feature-test-creator.md`

**Description:** Agent that writes `.feature` Gherkin files wiring existing steps together. Deliberately a leaf agent (no `Task` tool) — if a step or Page Object is missing, it reports the gap instead of building it.

**Acceptance criteria:**
- [x] Frontmatter grants file read/write/edit tools only — no `Task`, no Playwright MCP
- [x] Instructions require: one file per capability under `Features/<Capability>/`, every step line verified against real `[Binding]` attribute text via grep before being written, reuse of existing API-backed setup steps over UI-derived state
- [x] Explicitly states it does not call other agents — gap-reporting only

**Verification:**
- [ ] Manual: invoke against a scenario whose steps already exist, confirm the generated `.feature` file's every line binds to a real method

**Dependencies:** Task 12

**Files touched:**
- `.claude/agents/feature-test-creator.md`

**Estimated scope:** Small

---

### Task 21: `test-plan-creator.md`

**Description:** Agent that turns a page/story/coverage gap into a structured test-plan document under `docs/test-plans/` for engineer review — output is a proposal, never a `.feature` file.

**Acceptance criteria:**
- [x] Frontmatter grants Playwright MCP (for standalone use without a prior `researcher-agent` pass) + Read/Glob/Grep/Write (no `Edit` — it only ever creates new plan docs, doesn't need to modify code)
- [x] Instructions specify the output structure (scope, existing-coverage cross-check via grep, prioritized candidate cases, open questions) and require grounding cases in the real page (via MCP) or an explicit plain-language description, never fabricated page details
- [x] `docs/test-plans/README.md` created as the output folder's convention doc

**Verification:**
- [ ] Manual: invoke with a page/description, confirm the plan doc lands under `docs/test-plans/` with prioritized, non-duplicate cases

**Dependencies:** None beyond the E2E slice existing to check for duplicate coverage against

**Files touched:**
- `.claude/agents/test-plan-creator.md`
- `docs/test-plans/README.md`

**Estimated scope:** Small

---

### Task 22: `bug-creator.md`

**Description:** Agent that investigates a failing test/anomaly and writes a bug report under `docs/bug-reports/` — folds in `test-fixer`'s old diagnostic instinct (check the healing report before assuming a real bug) but never edits code.

**Acceptance criteria:**
- [x] Frontmatter grants Read/Glob/Grep/Write/Bash (for `dotnet test`/`allure-results` inspection) + Playwright MCP — deliberately **no `Edit`**
- [x] Instructions specify an explicit investigation order: self-healing report first, then genuine API business-logic failures (responseCode body, not just transport status), then live reproduction, only then conclude drift vs. data/env issue vs. real defect
- [x] `docs/bug-reports/README.md` created as the output folder's convention doc

**Verification:**
- [ ] Manual: intentionally break a locator (no working fallback), run the agent against the failure, confirm it correctly attributes it to drift via the exception's attempted-selector list rather than mis-filing it as a product bug

**Dependencies:** Task 12 (needs the healing-report mechanism to exist)

**Files touched:**
- `.claude/agents/bug-creator.md`
- `docs/bug-reports/README.md`

**Estimated scope:** Small

---

### Task 23: `researcher-agent.md`

**Description:** Agent that browses a live page via Playwright MCP, checks it against existing repo coverage, and — per the user's specified flow — dispatches `test-plan-creator` directly for gaps, then `test-orchestrator` once a plan is approved.

**Acceptance criteria:**
- [x] Frontmatter grants Playwright MCP + Read/Glob/Grep + `Task` (one of only two agents with dispatch power)
- [x] Instructions require: real browse-and-snapshot before describing a page (no assumed markup), explicit cross-check of `Features/**/*.feature` and `Sample.PageObjects/*.cs` for existing coverage, stopping for review after `test-plan-creator` rather than auto-proceeding to `test-orchestrator` without approval
- [x] Explicitly restricts its dispatch power to only `test-plan-creator` and `test-orchestrator` — not the builder agents directly

**Verification:**
- [ ] Manual: point it at a live page with partial coverage, confirm it correctly separates covered-vs-gap and dispatches `test-plan-creator` only for the gap

**Dependencies:** Task 21 (`test-plan-creator` must exist to dispatch to), `.mcp.json`

**Files touched:**
- `.claude/agents/researcher-agent.md`

**Estimated scope:** Small

---

### Task 24: `test-orchestrator.md`

**Description:** Single entry point that routes an incoming request to `pageobject-creator`/`step-creator`/`feature-test-creator`/`bug-creator`/`test-plan-creator`, in dependency order, without ever editing files itself.

**Acceptance criteria:**
- [x] Routing rules are explicit and unambiguous, keyed off request type (failing test → `bug-creator`; needs scoping first → `test-plan-creator`; ready to build → Page Objects, then steps, then feature, in that order, each dispatch only after confirming via `Read`/`Grep` that it's actually needed)
- [x] Minimal tool access — `Read`, `Glob`, `Grep`, `Task` only; no `Write`/`Edit`
- [x] Instructions require reading each specialist's returned summary before deciding whether the next step in the chain is still needed (avoids redundant dispatches)

**Verification:**
- [ ] Manual: three sample requests (a full "build a test" request, a "scope coverage first" request, and a "this test failed" request) each route correctly and in the right order

**Dependencies:** Tasks 18, 19, 20, 21, 22

**Files touched:**
- `.claude/agents/test-orchestrator.md`

**Estimated scope:** Small

---

## Phase 6: Docs & Polish

### Task 25: Root `README.md`

**Description:** Sales-facing front door — built ahead of the rest of Phase 6 (per explicit user request) since it only depended on Phases 0–2 (real code to reference) and the now-complete Phase 5 (agents to document), not on the deeper `docs/` set below. CI badges were added once Task 16 (GitHub Actions) landed shortly after, in the same session.

**Acceptance criteria:**
- [ ] Architecture section with a project-dependency diagram and the named design-pattern list (Factory, Facade, Component Object, Strategy/self-healing, DI-scoped-per-scenario, LIFO registry, Builder)
- [ ] Self-healing flow diagram referencing the real `HomePage.LoggedInAsText` example
- [ ] Scenario-lifecycle sequence diagram referencing `TestDependencies.CreateServices()` → `ScenarioHooks.AfterScenario`
- [ ] "Adding a new test" walkthrough + flowchart, referencing the real `Login.feature`/`LoginSteps.cs` slice
- [ ] Agent-suite table (all 7 agents, when to use each) + orchestration diagram covering `test-orchestrator`'s dispatch and `researcher-agent`'s direct `test-plan-creator`→`test-orchestrator` chain
- [ ] Install/run instructions matching `spec.md`'s Commands section, plus the VSCode Cucumber setup note

**Verification:**
- [ ] Mermaid blocks render without syntax errors (GitHub preview or local Mermaid check)
- [ ] Human review

**Dependencies:** Phase 2 complete (real code to reference), Phase 5 complete (agents to document)

**Files touched:**
- `README.md`

**Estimated scope:** Medium

---

### Task 26: `docs/architecture.md`

**Description:** Names every design pattern used and why — the core "prove you know what you're doing" sales document.

**Acceptance criteria:**
- [ ] Covers: Factory (browser/context), Facade (`BaseApiClient`), Component Object (`Elements/`), Strategy (self-healing candidate resolution), DI-scoped-per-scenario (why no statics), LIFO registry, Builder (data builders)
- [ ] Each pattern has a short "why this, not the naive alternative" note

**Verification:**
- [ ] Human review

**Dependencies:** Phase 2 complete (needs real code to reference)

**Files likely touched:**
- `docs/architecture.md`

**Estimated scope:** Small

---

### Task 27: `docs/getting-started.md`

**Description:** Buyer onboarding: clone → swap `Sample.*` projects for your own app → run.

**Acceptance criteria:**
- [ ] Step-by-step from `git clone` to a first green `dotnet test` against the buyer's own app
- [ ] Explicitly states which projects/namespaces are framework (keep) vs. sample (replace)

**Verification:**
- [ ] Human review; ideally dry-run by someone unfamiliar with the repo

**Dependencies:** Phase 4 complete

**Files likely touched:**
- `docs/getting-started.md`

**Estimated scope:** Small

---

### Task 28: `docs/azure-devops-mcp-setup.md`

**Description:** Generic ADO MCP wiring instructions with placeholder org/project/PAT, since no live ADO org exists for this template.

**Acceptance criteria:**
- [ ] Shows the MCP config shape with placeholders clearly marked
- [ ] Explains what `test-plan-creator`/`feature-test-creator` do with a fetched test case (pull title/steps from ADO Test Plans → scaffold the matching `.feature` file)

**Verification:**
- [ ] Human review

**Dependencies:** Tasks 20, 21

**Files likely touched:**
- `docs/azure-devops-mcp-setup.md`

**Estimated scope:** Small

---

### Task 29: ADRs

**Description:** Record the key non-obvious decisions as ADRs.

**Acceptance criteria:**
- [ ] ADRs for: Reqnroll+NUnit over alternatives, `HttpClient` over RestSharp, custom self-healing over an external service (e.g. Healenium), no static drivers/DI-scoped-per-scenario, LIFO test data registry, and the Phase-5-agent redesign (4 agents → 7, `test-fixer` folded into `bug-creator`)

**Verification:**
- [ ] Human review

**Dependencies:** None (can run parallel to other Phase 6 tasks)

**Files likely touched:**
- `docs/adr/0001-reqnroll-nunit.md` (and siblings)

**Estimated scope:** Small

---

## Definition of Done (project-wide)

Every task above additionally clears the standing bar from `spec.md`'s Boundaries section where applicable: `dotnet build`/`dotnet test` clean, no secrets committed, no static mutable state introduced, no `UiElement` without a `description`, no unlogged healing event.
