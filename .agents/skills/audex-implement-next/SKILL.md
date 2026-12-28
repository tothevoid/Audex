---
name: audex-implement-next
description: Implement one approved Audex task or an explicit group under human review. Use after start or acceptance.
---

# Execute one increment

Main follows audex-orchestrator delegation and Git rules. Read only the header, selected task and dependency statuses. Require approved plan and tasks, no outstanding REVIEW, and accepted dependencies. Choose first eligible unchecked Tnnn before Bugs & Improvements. Ignore parallel markers. For explicit Batch choose only listed IDs, in order, within the combined limits unless waived. Stop on unmet dependencies. Never expand scope.

1. Ask audex-docs to persist current_task and IN_PROGRESS before edits. Capture the starting HEAD and scoped working state via developer. For existing edits use a task-local before/after comparison including untracked paths, preserve others' work and pause on unresolved overlap. No stash, reset or auto-stage.
2. Assign one isolated developer to implement only this increment, including any needed tests within its scope, reading applicable domain guides. No builds, test runs, commits or Docs writes by developer. Self-review the delta and report stats, paths, risks, manual check and incidental findings. Pause for splitting or explicit exception if expected or actual size exceeds limits. No opportunistic cleanup.
3. Delegate tracking and findings to audex-docs. Record unrelated B/I/D entries under final Bugs & Improvements with origin, priority, repo and impact, deduplicate. Fix regressions introduced here within scope. For external blockers mark BLOCKED and explain the decision required.
4. Run audex-code-review. On success have audex-docs set REVIEW and save a short review record under the task (paths, baseline, reproducible scoped change fingerprint including new files from developer, checks and omissions), leave boxes unchecked and confirm persistence. Report ID, purpose, task-only file stats, actual checks with omissions, review focus, short manual steps and findings. Stop for human acceptance. No next task or commit.
