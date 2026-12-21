---
name: audex-code-review
description: Run independent Audex review and validation of a scoped increment. Use for code checks or a read-only review request.
---

# Verify the scoped delta

Follow audex-orchestrator. For implementation have audex-docs record VERIFYING. For standalone review keep everything read-only and report findings without fixes or state transitions.

Delegate code builds and focused tests to Audex/.agents/agents/validator.md with the actual scope (server, client or full) and supported test selector (none, auth, s3 or explicitly requested all). Include targeted acceptance checks. Ask before long suites unless already authorized. Skip builds/tests for Markdown only. Report gaps and actual results.

Use a separate read-only Audex/.agents/agents/rule-reviewer.md worker with "Scope: diff; Lint: true" for code. Pass task scope, baseline reference, changed paths including new files, acceptance criteria and exclusions. Require task-only correctness, regression, conventions, lint and size review. Return severity, file/line, impact, missing evidence. Never treat unrelated pre-existing changes as this task.

For in-scope failures record FIXING via audex-docs, send concise findings to developer, then ask the same validator and reviewer to recheck changed paths. If workers expired, restore from scoped evidence. On unresolved failures, unavailable required checks or no progress report BLOCKED. Only return ready for user review when required checks pass.
