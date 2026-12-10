# Part 16: Branch report (extends BOM) — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Approved by the owner (design); implemented without a new table.

## 1. Goal
On any node of a project's product tree, download a detailed Excel workbook of what is done and what remains: a general summary of
the branch, then one sheet per direct child with every item under it, then all tasks and all purchases of the branch.

## 2. Endpoint
`GET /api/v1/nodes/{id}/report`, requires `projects.view`, rate limit `Heavy`.

| Result | When |
|---|---|
| 200, `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `Content-Disposition: attachment; filename*=UTF-8''تقرير-<node code>-<yyyy-MM-dd>.xlsx` | the node exists |
| 404 `BomNode.NotFound` (problem+json, Arabic) | unknown node |
| 401 / 403 | anonymous / without `projects.view` |

The API has no CORS policy (same origin behind the proxy), so no exposed-headers list is needed.

## 3. Rules
| # | Rule |
|---|---|
| R1 | Only the node's project is read: its tree, the routing operations, purchase requests and tasks of the subtree, owners, suppliers, project and company name. |
| R2 | Items are every node of the subtree (the node itself included) depth first in tree order. Level is relative to the chosen node. |
| R3 | Progress per item is `ProgressRollup.Of`, rounded to 1 decimal. Status: `منجز` (>= 100), `قيد التنفيذ` (> 0), `لم يبدأ` (0). |
| R4 | Total quantity = production quantity x quantity per end product. |
| R5 | Operations (items not decided as buy): done = completed or progress 100; in progress = progress > 0; done hours = planned x operation progress. |
| R6 | Purchasing (items decided as buy): the latest request of the node (by creation time): number, current stage (`PurchaseLabels.Status`), stages done / 10, awarded suppliers (or the request's supplier), ETA = revised ETA else ETA, received = warehouse-receipt stage done. |
| R7 | Tasks on the node itself: open = not completed and not rejected; late = open with due date before today (UTC); rejected tasks count only in the total. |
| R8 | Cost only with `costing.view`. Unit cost = `CostRollup`, so it is cumulative (children included); total = unit cost x total quantity; executed = total x progress / 100 (**an estimate by progress, not money spent**); remaining = total - executed. Without the permission there are no cost columns, cards or cells at all. |
| R9 | A node with no children gets one sheet for itself. |

## 4. Workbook
All sheets: right-to-left, font IBM Plex Sans Arabic, A4 landscape, fit to one page wide, header rows repeat, footer "page X of Y" and generation date.
Top band (company, title, branch, project, quantity, date) in forest `#054239` with a thin wheat `#B9A779` line. Zebra `#F7F6F1`, status colours
(done `#2F7A5C`/`#E2F1EA`, in progress `#A8741A`/`#F8EED8`, not started `#9B2C3A`/`#F4E3E5`), progress data bar `#2C6A5F`.

1. **الملخص العام**: KPI cards (progress, items, done / in progress / not started, made / bought, operations done / remaining, hours planned / done / remaining,
   purchases received / open, tasks done / open / late, cost total / executed / remaining if permitted); table **الفروع المباشرة** (code as a link to its
   sheet, name, decision, owner, progress bar, status, remaining hours, open purchases, open and late tasks, cost); table **ما تبقّى** (every item not done,
   by level, with what is missing: operations left, awaiting stage, late or open tasks).
2. **One sheet per direct child** (name = code without `[]:*?/\`, at most 31 characters, unique): back link, KPI cards, grouped header, frozen header and
   filter. Columns, by group:
   - بيانات الصنف: الرمز، الاسم (indented), المستوى، القرار، المسؤول، الكمية لكل أب، الوحدة، الكمية الإجمالية
   - الإنجاز: الإنجاز (data bar), الحالة
   - التصنيع: العمليات، منجزة، قيد التنفيذ، لم تبدأ، ساعات مخططة، ساعات منجزة، ساعات متبقية
   - الشراء: رقم الطلب، المرحلة الحالية، المراحل المنجزة (x/10)، المورّد، الوصول المتوقع، مستلم
   - المهام: المهام، منجزة، مفتوحة، متأخرة
   - الكلفة (costing.view only): كلفة الوحدة، الكلفة الإجمالية، المنفَّذ (تقدير بالإنجاز)، المتبقي
3. **المهام**: branch, item code and name, task number, title, assignee, status, due date, late.
4. **المشتريات**: branch, item code and name, request number, current stage, stages done, suppliers, ETA, received.

## 5. Code
`Application/Features/Bom/Reports/Queries/GetBranchReport` (query, handler, `BranchReportFile`), `Application/Features/Bom/Reports/Common`
(builder, input), the port `Application/Abstractions/Reports/IBranchReportWorkbook` and its plain data model, `Infrastructure/Reports` (ClosedXML writer),
`Api/Endpoints/Bom/Reports/GetBranchReport`. ClosedXML (MIT) is referenced by Infrastructure only.

## 6. Tests
Writer: `tests/Erp101.Infrastructure.UnitTests` (sheet names and order, right-to-left, cost columns absent, links, filter, name sanitising).
API: `tests/Erp101.IntegrationTests/Bom/BranchReportTests.cs` (200 + content type + openable workbook, leaf, no costing.view, 404, 403/401, demo project).
