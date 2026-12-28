---
name: audex-review-tasks
description: Audit or split Audex Spec Kit tasks before implementation or after scope changes.
---

# Review task boundaries

Assign a fresh read-only planner to compare the selected spec, plan and tasks with dependency order and acceptance coverage. Ignore everything from the final Bugs & Improvements heading for scheduling. Flag missing, duplicate or circular IDs and uncaptured requirements.

Each Tnnn delivers one coherent, independently verifiable outcome and leaves the project working. Look for an action with repo and paths, an observable result with a focused check, and a compact size estimate. Include dependencies and exclusions only when they affect execution. Aim for 3–5 minutes of review, at most 100 production lines (additions plus deletions) and five production files. Count changed tests and generated outputs separately.

Flag duplicate prose or checks, work outside the approved plan, and tasks split only by file, layer, test case, or verification command. Reuse existing checks where they cover the changed behavior. Plan new tests with the change when required by the user or repo, or when they catch a concrete uncovered regression. A test-only task needs an independently required deliverable and a reason to do it separately. Link to shared checks and runbook steps.

Return offending IDs and suggested boundaries. Only audex-docs edits tasks.md. Preserve completed IDs and findings, update dependencies, invalidate tasks_approved on changes. Recheck revised tasks. Ask explicitly about indivisible exceptions before implementation. Stop with the compact plan for user approval.
