# Audex code review checklist

Use with the validator assignment and the applicable domain guides.

### 1. Naming & Identifiers
- **No Abbreviated or Single-Letter Names**: NEVER allow single-letter or abbreviated variables (`tz`, `tx`, `r`, `i`, `g`, `sec`, `dto`, `x => x.Id`). Keep `t` for the i18next cases defined in AGENTS.md. All other names must be descriptive (`transaction`, `timeZone`, `userProfile`, `item => item.Id`).
- **Mandatory `*Async` Suffix**: ALL asynchronous methods (`Task`, `Task<T>`, `Promise<T>`) across all backend layers and frontend API clients must end with `Async`.
- **DTO Naming**: All DTO classes and files must use PascalCase with the `Dto` suffix (e.g. `AccountDto.cs`), NEVER `*DTO`.

### 2. Frontend Guidelines (React 19 / Chakra UI v3)
- **Semantic Theme Tokens Only**: NEVER allow hardcoded hex/rgb/rgba colors in components. Must use semantic Chakra tokens (`background_main`, `background_primary`, `text_primary`, `text_secondary`, `border_primary`, `gain`, `loss`, etc.).
- **Zod Factories**: ALL Zod schemas must be factory functions accepting `t: TFunction`: `(t: TFunction) => z.object(...)`.
- **No Inline Fallbacks in `t(...)`**: Never allow `t("key", "Fallback text")`. Always call `t("key")`.
- **Strict Typing in Catch**: `catch (error: unknown)` or `catch (error)`, never `catch (error: Error)` or `any` casts.

### 3. Strict Domain Integrity & No Over-Defensive Nullability (Rules 6 & 11)
- **Reflect Domain Guarantees**: Reviewers MUST check entity definitions (`client/src/models/<domain>/*Entity.ts` or backend DTOs) when inspecting diffs.
- **Flag Defensive Spraying**: Flag any unnecessary `?.`, `?? null`, `?? ""`, `|| 1`, or `typeof x === '...'` on fields guaranteed non-nullable by domain contracts.
  - *Example violation*: `transactionType?.name` or `transactionType?.iconKey` when `transactionType` is a mandatory property of `TransactionEntity`.
  - *Example violation*: `typeof cashback === 'number'` when `cashback` is typed as `number`.
  - *Example violation*: `rate || 1` when `rate` is guaranteed by `CurrencyEntity`.
  - *Example violation*: `name || transactionType?.name || t(...)` when `transactionType.name` is guaranteed to be a non-empty string.
- **No Weakening Types for Compiler**: Flag any mandatory fields made optional (`?:`) or nullable to satisfy compiler variance.

### 4. UI Pattern Matching & Shared Component Reuse (No Reinventing the Wheel)
Inspect frontend diffs for ad-hoc markup that replicates existing components in `client/src/shared/components/`. Flag violations when custom markup is written instead of importing the standard component:
- **Metrics & Stats**:
  - *Ad-hoc Pattern*: Custom `Flex`/`Box` displaying a stat label + value + currency/delta.
  - *Standard Component*: `<StatsCard />`, `<NumericMetricItem />`, `<MetricsGrid />`, `<IndicatorCard />`, `<MoneyCard />`, `<TrendDiff />`.
- **Chart / Card Skeletons & Loaders**:
  - *Ad-hoc Pattern*: Ad-hoc spinners, custom centered `Skeleton` boxes for graphs or cards.
  - *Standard Component*: `<LoadingChart />`, `<LoadingCard />`, `<LoadingGrid />`, `<LoadingList />`, `<TableSkeleton />`.
- **Empty States**:
  - *Ad-hoc Pattern*: Ad-hoc "No data" / "Nothing found" texts with icons.
  - *Standard Component*: `<Placeholder />` or `<PlaceholderWrapper />`.
- **Button Groups & Toggles**:
  - *Ad-hoc Pattern*: Ad-hoc row of buttons toggling view mode, period, or grouping.
  - *Standard Component*: `<ButtonGroup />`, `<ChipGroup />`, `<ChartPeriodSelector />`.
- **Numeric & Date Inputs**:
  - *Ad-hoc Pattern*: `<Input type="number">` or raw inputs for currency/money/dates.
  - *Standard Component*: `<MoneyInput />` (mandatory for all amounts/quantities/percentages), `<DatePicker />`, `<DateSelect />`.
- **Tables & Pagination**:
  - *Ad-hoc Pattern*: Raw Chakra `Table` pagination or custom date cells.
  - *Standard Component*: `<TableWrapper />`, `<DataTable />`, `<CollectionPagination />`, `<TableDateCell />`.

**Violation format for duplicates**:
- Issue: "Reinventing existing UI component: ad-hoc <description> used instead of shared `<Component />` from `@/shared/components/`."

### 5. Backend Guidelines (.NET 10 / EF Core)
- **Clean Usings**: No inline fully-qualified namespace paths. `using` statements belong at the top.
- **Repository Scope**: `IRepository` and `IUnitOfWork` are strictly prohibited in composite, calculating, or reporting services; only primary domain services may use them.
- **Read Queries**: Read-only queries must use `.AsNoTracking()`.
