---
name: audex-resume
description: Resume Audex from tasks.md, report status, handle acceptance, corrections and stop requests in the main chat.
---

# Restore minimal state

Resolve specs/<feature>/tasks.md in Audex.Docs. If ambiguous ask which feature. Read YAML header first, then only current task and relevant dependencies. Treat T001 and **T001** alike. Ignore the final Bugs & Improvements section for execution. For legacy files delegate minimal header/section normalization to audex-docs, preserving checks, IDs and text. Never infer approval from missing data or a Git commit.

Interpret commands by intent in the user's language.

- A status request is read-only. Report progress, current IDs/state and counts of B/I/D. A stop request stops workers safely and preserves the actual checkpoint.
- A direct continuation command such as "Next", "Let's move on", or "Continue" restores the pending stage. If approvals are missing, return to audex-orchestrator for the first unapproved stage. In REVIEW, a direct continuation command counts as acceptance when the current review has already been shown to the user, the scoped changes match the saved record and the accepted IDs are unambiguous. If the review has yet to be shown, present it and wait, including after a restart when prior presentation cannot be verified. If the scope of batch or partial acceptance is ambiguous, clarify the IDs. BLOCKED means surface the blocker. For interrupted IN_PROGRESS, VERIFYING or FIXING inspect only that task’s existing changes via a worker and resume from verified evidence. If baseline or scope is unclear, stop before writes.
- A correction request during REVIEW reopens only that increment as FIXING. Pass feedback to the same developer if available, then repeat validation and review. Keep unchecked.
- Explicit acceptance applies only to the explicitly reviewed unchanged increment in REVIEW. For either explicit acceptance or a qualifying continuation command, ask a read-only worker to compare current scoped changes to the saved review record. On missing evidence or mismatch, revalidate and present a fresh REVIEW before acceptance. Have audex-docs tick only accepted IDs, set DONE, last_completed and last_commit (null unless verified for this task). Require persisted confirmation. No commit. If acceptance is partial keep remaining IDs in REVIEW.
- After full acceptance start the next eligible task via audex-implement-next unless the user requested a pause. For PENDING or DONE on continuation use the same selection. With no remaining primary tasks invoke audex-feature-review. If any remain blocked, report them instead. Never execute incidental findings without explicit selection and conversion into approved tasks.
