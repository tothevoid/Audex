---
name: audex-code-review
description: Run independent Audex review and validation of a scoped increment. Use for code checks or a read-only review request.
---

# Verify the scoped delta

Follow audex-orchestrator. For implementation have audex-docs record VERIFYING. For standalone review keep everything read-only and report findings without fixes or state transitions.

Use one independent [validator](../../agents/validator.md) for review, scoped ESLint, builds and focused tests. Send the task scope, baseline reference, changed paths including new files, acceptance criteria, exclusions, build scope and approved test selector in one assignment. Require task-only correctness, regression, conventions and size review. Skip builds and tests for Markdown-only changes. Ask before long suites unless already authorized. For a standalone review, include only executable checks within the requested scope.

For in-scope failures record FIXING via audex-docs, send concise findings to the developer, then ask the same validator to repeat the affected checks against the changed paths. If its session expired, restore from scoped evidence. On unresolved failures, unavailable required checks or no progress report BLOCKED. Return ready for user review only after the required checks pass.

If a required test run is blocked at startup, report the failed prerequisite and the validator's actionable diagnostic. Leave the verification blocked until the prerequisite is restored or the user explicitly changes the verification scope.
