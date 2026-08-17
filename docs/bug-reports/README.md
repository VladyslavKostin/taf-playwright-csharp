# Bug Reports

Reports written by the `bug-creator` agent when it investigates a failing test or a coverage/behavior anomaly land in this folder.

## Convention

- One Markdown file per bug: `<yyyy-mm-dd>-<short-slug>.md`.
- Each file includes: summary, repro steps, evidence (Allure attachment references, self-healing report excerpt, screenshots/trace paths), severity, and suspected root cause.
- `bug-creator` only **writes reports** — it never edits framework or test code. If the self-healing report shows the "failure" was just locator drift with no working fallback, the report says so instead of filing a false bug.
