---
name: audex-orchestrator
description: Coordinate Audex feature planning, implementation and user acceptance across Audex and Audex.Docs. Use for feature requests and workflow commands in the main chat only.
---

# Audex orchestration

Resolve sibling roots Audex (code) and Audex.Docs (specs). Skills below are siblings of this directory. Read only the stage needed. Workers follow their assigned scope and never start another agent.

## Context and ownership
- Delegate exploration to a read-only analyst, docs to Audex.Docs/.agents/agents/audex-docs.md and implementation to a developer. Use one independent validator for code review and executable checks. Use fresh agents with fork_turns="none" or equivalent. If named agent types are unavailable, assign the role and absolute contract path to a generic agent. Use short task names with underscores. Never simulate a completed delegation.
- For a scoped increment, start the developer and validator with `gpt-6.2-sol` and `reasoning_effort: low` when model overrides are available. Choose `medium` at assignment for work that requires cross-component reasoning or complex regression analysis. Keep the validator responsible for the complete verification assignment.
- Send only roots, role, task IDs, relevant file/section references, decisions, permitted writes, validation and stop conditions. Workers read applicable AGENTS.md. One writer per repo. No nested delegation. Keep workers for corrections within this task, use fresh ones next task. If isolated delegation is unavailable, report the limitation before code work.
- Request compact results with paths, evidence, risks and blockers. Target 800 tokens for research, 1000 for architecture, 400 for implementation, 700 for combined verification, and 150 for tracking. Keep large logs, diffs and source out of chat unless requested or needed to diagnose a specific failure. Reuse scoped evidence and batch independent reads.
- Use one main chat for the spec. When context grows, compact between increments and resume from the persisted task state.
- Never commit, amend or push Audex. Only audex-docs may commit Docs on a separate explicit docs commit request. Spec Kit scripts and hooks must respect these limits. No automatic staging, branching or publication.

## Waiting

- Start independent assignments together and finish useful independent work before waiting. Use completion notifications if the runtime can resume the active turn on a worker update.
- Otherwise call `wait_agent` with `timeout_ms: 60000`. It returns early when a worker responds. Use a smaller timeout only if the tool enforces a lower maximum.
- If the wait times out without an update, repeat the same wait directly. Skip status listings, duplicate reads, follow-ups to the worker and progress messages on empty timeouts. Act when a worker reports completion or a blocker, the runtime reports a failure, or the user provides new input.

## Routing

Interpret commands by intent in the user's language.

1. For a new feature or a planning request, have audex-docs run the installed speckit-specify, clarify as needed and speckit-plan in Docs. Resolve product questions with the user. For legacy items migrate the selected item first. Prefer the smallest design that meets the feature requirements and reuses existing workflows. Plan focused verification of changed behavior and material risks. Prefer existing checks and justify new tests or wider coverage by the requirement or regression they cover. Return links, decisions, risks and stop for plan approval. No product code.
2. On plan approval delegate speckit-tasks then read-only speckit-analyze and audex-review-tasks. Show one concise entry per task with ID, outcome, size and check. Stop for task approval. Re-open affected approvals if requirements or scope change.
3. "Start" on a presented plan of tasks approves that list and starts one via audex-implement-next. "Approved" approves only the presented stage. Never use bulk speckit-implement. Batch requires explicit IDs and expires after that review.
4. Status, continuation, acceptance, correction, and stop requests route through audex-resume. A direct continuation accepts a previously shown unchanged REVIEW with unambiguous IDs. "Split" delegates splitting to audex-docs and repeats task review. "Review" requests audex-code-review only. After all accepted use audex-feature-review.
