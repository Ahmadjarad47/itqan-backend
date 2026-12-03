# Part 14: Dashboard analytics (extends Overview) — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Status: **awaiting owner approval. No code written yet.**

## 1. Goal
Turn the main dashboard into an analytics page: KPIs with period-over-period change and sparklines, trends, distributions and
"needs attention" lists, all computed by the server over everything stored, cheap enough to open all day.

## 2. Endpoint
`GET /dashboard/analytics?range=7|30|90` (default 30). Requires `dashboard.view`, rate limit `Heavy`.
`GET /dashboard` stays for now, marked obsolete in its description, and is removed once the frontend stops calling it.

## 3. Response (`AnalyticsResponse`)
`Range, From, To, GeneratedAt` plus sections. **A section is `null` when the caller lacks its permission**, so zero always means zero.

| Section | Permission | Contents |
|---|---|---|
| `Kpis` | per KPI, as its section | `Key, Value, Previous, DeltaPercent?, Series[]` (daily buckets for 7/30, weekly for 90; at most 30 points) |
| `Projects` | `projects.view` | total, active, count by status, top 8 by due date with progress |
| `Components` | `projects.view` | total, make, buy, undecided |
| `Purchases` | `procurement.view` | open, late, opened vs received per bucket, stage funnel (11), top 10 late (number, title, ETA, days late, supplier) |
| `Purchases.Spend` | + `costing.view` | spend (`UnitPrice × Quantity`) per bucket; null without the permission |
| `Operations` | `production.view` | running, late, count by location, completed per bucket, upcoming top 7, late top 10 |
| `Tasks` | `tasks.manage` | count by status, created and completed per bucket, overdue top 10 |
| `Stock` | `inventory.view` | below-minimum count, value on hand (from the cached inventory dashboard) |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| A1 | `range` must be 7, 30 or 90 | 400 `Dashboard.InvalidRange` |
| A2 | Anonymous gets 401; missing `dashboard.view` gets 403 | — |
| A3 | A section the caller may not see is not queried and is returned `null` | — |
| A4 | Every list has a constant cap (10, upcoming 7, projects 8) | — |
| A5 | Buckets are cut in UTC; the previous period has the same length, right before `From` | — |
| A6 | Delta % is `null` when the previous value is 0 | — |

## 5. Performance
- Cache **per section**, not per caller: key `analytics:{section}:{range}:{today}` in the section's cache area (`IVersionedCache`).
  Data is caller-independent, so authorization is applied after the cache read and nothing can leak through it.
- New cache areas `Production`, `Tasks`, `Organization`, mapped in `CacheInvalidationInterceptor`. Backstop lifetime 60s.
- One statement per figure group (`GroupBy(_ => 1)` with filtered counts), series by one grouped query covering both periods.
  `AsNoTracking`, projections only, no entity loading, no N+1, no `Task.WhenAll` on one context.
- Target: at most 15 SQL statements on a cold cache, 0 on a warm one (asserted with `QueryCounter`).
- No new indexes or migration unless `EXPLAIN` on the perf seed shows they are needed.
- Optional later: weak ETag + 304.

## 6. Tests
Figures match the seed; previous-period delta; range 15 → 400; 401/403; section null without permission; spend null without
`costing.view`; list caps; cold ≤ 15 and warm = 0 statements; cache resets after a write.

## 7. Open points for the owner
1. Spend chart requires `costing.view` (recommended; procurement prices are not hidden by it today).
2. UTC buckets vs the plant's local day.
3. Production orders by status is left out unless trivial.
