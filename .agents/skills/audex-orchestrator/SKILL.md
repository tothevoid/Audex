---
name: audex-orchestrator
description: Coordinate Audex feature planning, implementation and user acceptance across Audex and Audex.Docs. Use for feature requests and workflow commands in the main chat only.
---

# Audex orchestration

Resolve sibling roots Audex (code) and Audex.Docs (specs). Skills below are siblings of this directory. Read only the stage needed. Workers follow their assigned scope and never start another agent.

## Context and ownership
- Delegate exploration to a read-only analyst, docs to Audex.Docs/.agents/agents/audex-docs.md, implementation to a developer, checks to validator and rule-reviewer. Use fresh agents with fork_turns="none" or equivalent. If named agent types are unavailable, assign the role and absolute contract path to a generic agent. Use short task names with underscores. Never simulate a completed delegation.
- Send only roots, role, task IDs, relevant file/section references, decisions, permitted writes, validation and stop conditions. Workers read applicable AGENTS.md. One writer per repo. No nested delegation. Keep workers for corrections within this task, use fresh ones next task. If isolated delegation is unavailable, report the limitation before code work.
- Request compact results with paths, evidence, risks and blockers. Target 800 tokens for research, 1000 for architecture, 400 for implementation, 500 for review, 200 for checks, 150 for tracking. Keep large logs, diffs and source out of chat unless requested. Inspect targeted evidence on ambiguity. Preserve details needed to decide. No duplicate investigation.
- Never commit, amend or push Audex. Only audex-docs may commit Docs on a separate explicit docs commit request. Spec Kit scripts and hooks must respect these limits. No automatic staging, branching or publication.

## Routing
1. For a new feature or «Планируй», have audex-docs run the installed speckit-specify, clarify as needed and speckit-plan in Docs. Resolve product questions with the user. For legacy items migrate the selected item first. Return links, decisions, risks and stop for plan approval. No product code.
2. On plan approval delegate speckit-tasks then read-only speckit-analyze and audex-review-tasks. Show ID, purpose, size and check per task. Stop for task approval. Re-open affected approvals if requirements or scope change.
3. «Начинай» on a presented plan of tasks approves that list and starts one via audex-implement-next. «Согласовано» approves only the presented stage. Never use bulk speckit-implement. Batch requires explicit IDs and expires after that review.
4. «Статус», «Продолжай», «Принято», «Исправь», «Стоп» route through audex-resume. «Раздели» delegates splitting to audex-docs and repeats task review. «Ревью» requests audex-code-review only. After all accepted use audex-feature-review.
