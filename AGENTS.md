# Development Guidelines & Conventions for Audex

Core engineering standards, Git policies, search rules, and verification workflows for **Audex**.
- **Backend rules (.NET 10 / EF Core / Localization / Testing)**: see [server/AGENTS.md](server/AGENTS.md) (auto-loaded when working in `server/`).
- **Frontend rules (React 19 / Chakra UI v3 / i18n / Shared Utilities)**: see [client/AGENTS.md](client/AGENTS.md) (auto-loaded when working in `client/`).

> Before modifying backend or frontend files, ensure the corresponding domain guide (`server/AGENTS.md` or `client/AGENTS.md`) is loaded or read.

---

## 🧹 Clean Code & Engineering Standards

### 1. No Abbreviated or Single-Letter Variable Names
- **Meaningful Identifiers**: NEVER use abbreviated or single-letter variable names (`tz`, `tx`, `r`, `i`, `g`, `sec`, `dto`) except as specified below.
- **i18next exception** — Keep `t` in `const { t } = useTranslation()` and in parameters typed as `t: TFunction`. Do not alias it to `translate`.
- **Expressive Naming**: Use full descriptive domain names for all variables, parameters, lambdas, and properties (`timeZone`, `transaction`, `row`, `importer`, `security`, `group`, `userProfile`).

### 2. Method Decomposition & Single Responsibility
- **Logical Chunking**: Group method bodies into cohesive blocks with clear intent.
- **Avoid Oversized Methods**: Decompose complex workflows into small, focused helper methods or domain services with descriptive names.

### 3. Clean Namespace Usings on Backend
- **Avoid Fully-Qualified Type Paths**: Do NOT inline full namespaces (e.g. `Audex.Application.Services.Common.TimeZoneService`). Place `using` directives at the top of C# files.

### 4. Leverage & Reuse Existing Codebase & Shared Utilities
- **Explore Before Creating**: Check existing utilities/services before writing new helpers (`client/src/shared/utilities/`, `dateUtils`, formatters, `arrayUtilities`, `webApiUtilities`, base repositories).
- **No Redundant Boilerplate**: NEVER reimplement loops, searches, date/money formatting, GUID generation, or error parsing if a shared utility already exists.

### 5. Strict Typing & No Type Crutches
- **No `any` or `unknown` Cast Crutches**: Define concrete domain interfaces, props, or form models instead of casting through `any` or `unknown`.
- **Valid TypeScript `catch` Syntax**: Use `catch (error: unknown)` or `catch (error)` (never `catch (error: Error)`). Extract details via `parseErrorMessage` and `parseErrorCode`.
- **No Ghost/`Any*` Aliases**: Delete obsolete bridge types/aliases (`AnyWidgetDescriptor`, etc.) completely.
- **Semantic Base Types**: Use explicit domain base types (`BaseWidgetSettings`, `BasePluginConfig`) rather than raw `Record<string, unknown>` across props and contracts.

### 6. Strict Domain Integrity & No Weakening for Compiler
- **Enforce Domain Invariants**: NEVER make mandatory entity/form fields optional (`?:`) or nullable just to satisfy compiler variance or generic assignability.
- **Adapters at Boundaries**: Bridge polymorphic type differences at integration boundaries via adapter/descriptor patterns rather than degrading domain models.

### 7. Dependency Inversion in Types & Contracts
- **No Upward Dependencies**: Abstract contracts, base types, and generic registries (`types.ts`, base descriptors) MUST NEVER import concrete feature implementations to build closed unions. Concrete modules depend on base contracts, never the reverse.

### 8. Zero Dead Code & Immediate Cleanup
- **Immediate Cleanup**: Remove obsolete constructs, unused imports, commented-out code, debug `console.log`s, temporary adapters, and unused function/component parameters immediately.

### 9. Transparent Linter & Tooling Diagnostics
- **No Silent Rule Disabling**: Never silently disable or suppress new linter/compiler diagnostics (e.g. React Compiler rules) without first analyzing them and presenting architectural trade-offs to the user.

### 10. Git & Version Control Policy
- **Commit Prohibition in Main Repo (`Audex`)**: The agent MUST NEVER run `git commit`, `git amend`, or `git push` in `Audex`. All commits/pushes in the main repository are handled exclusively by the user.
- **Documentation Repo (`Audex.Docs`) Policy**:
  - The main agent delegates all documentation modifications and commits to the `audex-docs` subagent.
  - **No Autonomous Commits**: Never commit docs immediately after implementing a feature; wait for user review and explicit approval (e.g. `"commit docs"`, `"ready to commit"`).

### 11. No Over-Defensive Nullability
- **Reflect Domain Guarantees**: Never spray unnecessary `?`, `| null`, `?.`, `?? null`, or `?? ""` on fields guaranteed by design across backend DTOs and frontend models. Reserve `null`/`undefined` strictly for genuine domain absence (e.g. "All Accounts" filter where `brokerAccountId` is null).

### 12. Lightning-Fast Codebase Search & Inspection Patterns for Agents
- **No Blind Recursive Traversals**: NEVER run `Get-ChildItem -Path . -Recurse` or `Select-String` from the workspace root. Scanning `client/node_modules` (29,000+ files), `server/**/bin`, `server/**/obj`, and `.git` stalls commands for tens of seconds.
- **Code/Text Search (`git grep`)**: Always use `git grep -n -i "<pattern>"` (~100–200 ms; searches tracked files only).
- **File Lookup (`git ls-files`)**: Always use `git ls-files "*<pattern>*"` (~50–70 ms).
- **Scoped Subdirectory Search**: For untracked/newly created files, target `client/src` or `server/src` directly—never the root.
- **Ripgrep (`rg`)**: When available, scope explicitly (`rg "<pattern>" client/src server/src`).

### 13. Platform-First & Native Web/Runtime Standards
- **Leverage Standard Runtimes Before Custom Data/Utilities**: NEVER hardcode static dictionaries, registries, or enums for standardized domain entities (currencies, countries, locales, timezones, units of measure, plural rules) without first checking standard platform APIs.
- **Modern ECMAScript / Browser First**: Always prefer native `Intl` APIs (`Intl.supportedValuesOf('currency' | 'calendar' | 'timeZone' | ...)`, `Intl.DisplayNames`, `Intl.NumberFormat`, `Intl.DateTimeFormat`, `Intl.RelativeTimeFormat`, `Intl.Segmenter`), `structuredClone`, `URL`, `FormData`.
- **Augment, Don't Reimplement**: If feature requirements demand priority ordering, filtering, or custom metadata (e.g. popular currencies or timezones on top), build a lightweight projection/decorator *on top of* the native runtime registry rather than creating an isolated hardcoded array from scratch.
- **Zero Redundant Data Bundling**: Do not bloat client bundles with static dictionaries or polyfills that the JavaScript engine already provides natively with full localization.

---

## 📚 Documentation Delegation via `audex-docs` Subagent & Spec Kit
- **Strict Delegation of All Documentation Work**:
  - The main agent MUST NEVER author, edit, or commit documentation files directly in `Audex.Docs`.
  - ALL documentation workflows (feature specifications, architecture decisions, roadmap tracking, lifecycle transitions, and documentation Git operations) MUST be delegated exclusively to the `audex-docs` subagent (`TypeName: "audex-docs"`).
  - Derive capabilities, task lifecycle workflows, and interaction protocols directly from the `audex-docs` subagent definition.
- **Spec Kit Workflow & Legacy Migration Rule**:
  - `Audex.Docs` uses **GitHub Spec Kit** (`../Audex.Docs/.specify/memory/constitution.md`, `../Audex.Docs/specs/<NNN>-<slug>/`).
  - **New tasks** are authored in Spec Kit format (`spec.md`, `plan.md`, `tasks.md`).
  - **Existing legacy tasks** in `current/`, `next/`, and `future/` (`<task-slug>/README.md`) MUST be converted to Spec Kit format before implementation begins.

---

## 🔄 Verification & Quality Gate
- **Strict Prohibition on Direct Execution in Main Context**:
  The main agent MUST NEVER run `dotnet build`, `npm run build`, or `dotnet test` directly in its own session via `run_command`. ALL compilation, builds, and test executions MUST be delegated exclusively to the `validator` subagent.
- **Verification Delegation via `validator`**:
  - **Documentation / Markdown only**: Never run builds or tests. Report completion immediately.
  - **Code Changes**: Always delegate build verification and test execution to the `validator` subagent (`TypeName: "validator"`).
  - Pass the target scope per [.agents/agents/validator.md](.agents/agents/validator.md):
    `Prompt: "Scope: server | client | full; Tests: none | all | auth | s3"`
  - Fix any compilation or test diagnostics returned by `validator` before reporting back.
- **Code Review & Linting Delegation via `rule-reviewer`**:
  - Before finalizing non-trivial code changes, delegate architectural convention checks and ESLint verification to the `rule-reviewer` subagent (`TypeName: "rule-reviewer"`).
  - Use its contract in [.agents/agents/rule-reviewer.md](.agents/agents/rule-reviewer.md): pass `Prompt: "Scope: diff; Lint: true"`.
  - Fix any naming, async suffix, theme token, or ESLint violations returned by `rule-reviewer`.
- **Subagent Session Retention & Reuse (`send_message` vs `invoke_subagent`)**:
  - Retain the `conversationId` returned from `invoke_subagent` for both `validator` and `rule-reviewer`.
  - When fixing review violations or compilation errors, NEVER invoke a new subagent instance for re-verification. Send follow-up messages to the existing subagent via:
    `send_message(recipient: conversationId, message: "Recheck: Fixed <issue>.\nTouched: <path/to/file>")`
  - Do NOT paste raw diffs in chat; the subagent directly inspects `git diff -- <file>` using its conversational memory.
  - This preserves subagent conversation context, avoids cold starts, and prevents redundant re-inspection.
- **User Confirmation for Test Suites**: Once builds succeed, ask the user before requesting long test suites (`Tests: all`), unless explicitly requested upfront.

## Audex incremental development

For feature work in the main chat use [.agents/skills/audex-orchestrator/SKILL.md](.agents/skills/audex-orchestrator/SKILL.md). Delegate analysis, implementation, documentation and independent checks to isolated subagents with minimal context. Workers perform only their assigned role without further delegation. In Codex use available spawn and follow-up tools with the referenced role files, including [audex-docs](../Audex.Docs/.agents/agents/audex-docs.md).

Use sibling Audex.Docs/specs/<feature>/tasks.md for state. Require plan and task approval. One reviewable increment at a time (100 production lines, 5 files, tests and generated output reported separately). Batch only by explicit IDs. Stop at unchecked REVIEW until human acceptance. Never auto-run Bugs & Improvements or bulk implementation. Acceptance does not authorize Git operations.

Plan tasks by observable outcome. Keep each entry to the action and paths, result and focused check, and size estimate. Add dependencies and exclusions only when they affect execution. Reuse existing checks and plan any required new tests with the change. A separate test task needs an independently required deliverable.

A direct continuation command such as "Next", "Let's move on", or "Continue" accepts the current increment when the user has already seen that REVIEW, the scoped changes match the saved review, and the task IDs being accepted are unambiguous. Interpret equivalent commands in the user's language. After full acceptance, start the first eligible next task unless the user requested a pause. Route continuation commands through audex-resume. If the review has yet to be shown, its evidence is missing or mismatched, or the accepted IDs are unclear, show or refresh the review or clarify the IDs before recording acceptance. Outside this REVIEW case, continuation follows the existing status and approval gates.
