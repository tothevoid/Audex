---
name: audex-review-tasks
description: Audit or split Audex Spec Kit tasks before implementation or after scope changes.
---

# Review task boundaries

Assign a fresh read-only planner to compare the selected spec, plan and tasks with dependency order and acceptance coverage. Ignore everything from the final Bugs & Improvements heading for scheduling. Flag missing, duplicate or circular IDs and uncaptured requirements.

Each Tnnn delivers one coherent, independently testable change with a working project afterwards. Require repo, paths, dependencies, estimated additions plus deletions, acceptance criteria, verification and exclusions. Aim for 3–5 minutes, at most 100 production lines and five production files. Count tests and generated outputs separately and expose their review cost. Plan tests with behavior.

Return offending IDs and suggested boundaries. Only audex-docs edits tasks.md. Preserve completed IDs and findings, update dependencies, invalidate tasks_approved on changes. Recheck revised tasks. Ask explicitly about indivisible exceptions before implementation. Stop with the compact plan for user approval.
