# Test Plans

Test-plan documents written by the `test-plan-creator` agent (directly, or via `researcher-agent` after it finds a coverage gap on a live page) land in this folder.

## Convention

- One Markdown file per feature/page under review: `<feature-or-page-slug>.md`.
- Each file lists candidate test cases with: title, preconditions, steps, expected result, and a suggested priority.
- These are proposals for **engineer review**, not committed test coverage — nothing here is executable. Once a case is approved, hand it to `test-orchestrator` to generate the actual `.feature`/step/page-object code.
