# Part 06: Procurement (suppliers, purchase requests, quotes, MCDM) — spec

> Phase 0 of the [pipeline](../MODULE-PIPELINE.md). Status: **delivered** (spec approved 2026-11-26, decisions in §8 as approved).
> Tests: `tests/Erp101.Domain.UnitTests/Procurement/PurchaseRequestTests.cs` and `tests/Erp101.IntegrationTests/Procurement/ProcurementTests.cs`. Examples: `docs/http/06-procurement.http`.
> Written in English from this part on (shorter); earlier specs are Arabic.
> Reference: `frontend/src/app/domain/models/{purchase,supplier}.ts`, `domain/rules/{purchase-flow,mcdm}.ts`,
> `application/state/{purchase,supplier}.store.ts`, `application/use-cases/{purchase-workflow,sourcing}.use-case.ts`,
> `features/procurement/*`, `features/warehouse/supply`, `infrastructure/seed/{procurement,catalog}.seed.ts`.

## 1. Goal
- **Suppliers:** name, category, rating 1–5, contact person, phone, email, city.
- **Purchase requests** (PR-YYYY-NNN), three kinds:
  - **component**: opened automatically when a tree component is decided **buy** (part 03 `SourcingDecided`);
  - **standalone**: not linked to a project;
  - **supply**: refill of a warehouse card (from the warehouse's supply screen).
- Each request walks **10 fixed stages**: technical info → market research → RFQ sent → options presented → MCDM decision →
  PO created → lead time (ETA) → delivered → quality control → warehouse receipt.
- Along the way: **RFQ contacts** (who was asked, how, reply due), **quotes** (price, lead time, shipping, terms,
  warranty, validity), an **MCDM matrix** (weighted criteria, 1–10 scores, ranking) and the **chosen quote**.
- **Warehouse receipt** brings the quantity into stock (part 05) at the chosen price.

## 2. Tables (schema `procurement`)
| Table | Columns | Constraints |
|---|---|---|
| `suppliers` | `id`, `name`, `category`, `rating`, `contact_person`, `phone`, `email`, `city` + stamps + `xmin` | `name` unique; `rating` 1–5 |
| `purchase_requests` | `id`, `number`, `title`, `project_id`, `node_id`, `material_id`, `warehouse_id`, `quantity`, `unit`, `priority`, `supplier_id`, `chosen_quote_id`, `unit_price`, `eta`, `revised_eta`, `quality_result`, `corrective_action`, `mcdm` (jsonb), `revision` + stamps + `xmin` | `number` unique; `node_id` unique when set (one request per component); `quantity` > 0 |
| `purchase_stages` | `id`, `request_id`, `key`, `position`, `done`, `date`, `start_date`, `note` | (`request_id`, `key`) unique |
| `supplier_contacts` | `id`, `request_id`, `supplier_id`, `contacted_at`, `channel`, `expected_reply_date`, `note`, `replied` | |
| `supplier_quotes` | `id`, `request_id`, `supplier_id`, `unit_price`, `lead_time_days`, `shipping_cost`, `payment_terms`, `warranty`, `valid_until`, `received_at`, `channel`, `note` | prices ≥ 0, lead time ≥ 0 |

- A request is **one aggregate**: stages, contacts, quotes and the MCDM matrix change through it and bump `revision`, so its
  ETag covers them all.
- `stock_movements.supplier_id` and `purchase_id` are added (part 05 left them for here); receipt source `supply` is added.

### Lists
| List | Values |
|---|---|
| Kind | `component`, `standalone`, `supply` (derived: node / material / neither) |
| Priority | `normal`, `high`, `urgent` |
| Stage key | `technical-info`, `market-research`, `rfq-sent`, `options-presented`, `mcdm-decision`, `po-created`, `lead-time`, `delivered`, `quality-control`, `warehouse-receipt` |
| Contact channel | `email`, `phone`, `whatsapp`, `visit`, `portal`, `other` |
| Quality result | `passed`, `failed` |

## 3. Permissions
| Operation | Permission |
|---|---|
| Read suppliers, requests, supply suggestions | `procurement.view` |
| Create/edit/delete requests, stages, contacts, quotes, MCDM, quality | `procurement.manage` |
| Create/edit/delete suppliers | `suppliers.manage` |
| Create a request (`POST /purchases`, used for supply requests from the warehouse) | `inventory.manage` **or** `procurement.manage` (a policy name `a\|b` means any of them) |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| R1 | Number `PR-<year>-<NNN>`, one after the year's highest | — |
| R2 | **Component requests:** deciding a component **buy** opens its request (title = component name, quantity = lot size, unit = component unit) unless one exists. Deciding **make** or undecided removes the request if no stage is done, else keeps it (as the front end). Same transaction as the decision | — |
| R3 | **Stages advance strictly in order and reopen only from the end** | 422 `Purchase.StageOrder` |
| R4 | Stage preconditions: market research needs a start date; RFQ needs ≥ 1 contact; options need ≥ 1 quote; MCDM needs a chosen quote; lead time needs an ETA; quality needs a result; warehouse receipt needs result **passed** and a destination warehouse | 422 `Purchase.StageBlocked` (with the reason) |
| R5 | Completing a stage without a date uses today; reopening keeps the date | — |
| R6 | A new quote marks that supplier's contact as replied | — |
| R7 | **Choosing a quote** sets the request's supplier and unit price. Editing the chosen quote's price updates the request's price; removing it clears both | — |
| R8 | MCDM: weights > 0 (normalised), scores 0–10 integers; score = Σ(weight × score/10) / Σweights × 100; rank by score. Default criteria: price 35, quality 30, delivery time 20, reliability 15 | 400 |
| R9 | **Warehouse receipt** (completing the last stage): a receipt movement (source `supply`, document = request number, supplier, request) of the quantity at the chosen price into: **supply** → its card at the request's warehouse; **component/standalone** → the purchased card with the component code (created if missing, kind `purchased`) at the request's warehouse. The card's cost follows the received price; the component is priced by the warehouse cards assigned to it (spec 03, B8) | — |
| R10 | Reopening the warehouse receipt is refused once received (stock already moved; correct with a return/adjustment) | 422 `Purchase.Received` |
| R11 | A request is deleted only while no stage is done | 409 `Purchase.Started` |
| R12 | Deleting a component (part 03) or project (part 02): its unstarted requests are deleted, started ones are unlinked (component and project cleared) | — |
| R13 | A supplier used by any request (contact, quote or chosen) is not deleted | 409 `Supplier.InUse` |
| R14 | Quality **failed** requires a corrective action note; changing the result back clears it | 400 |
| R15 | Supply suggestion: cards below their minimum, quantity = max − stock (or min − stock without a max), with any open supply request for the card | — |

**Computed per request** (list and detail): current stage, progress % (done/10), status label, market-research days,
ETA delay days, overdue contacts (reply date passed, not replied), quote totals (price × quantity + shipping), MCDM scores and ranks.

## 5. Endpoints (`/api/v1`)
**Suppliers**
| Endpoint | Permission | Notes |
|---|---|---|
| `GET /suppliers` | `procurement.view` | by name, with request count |
| `GET /suppliers/{id}` | `procurement.view` | + ETag |
| `POST /suppliers` | `suppliers.manage` | |
| `PUT /suppliers/{id}` | `suppliers.manage` | If-Match |
| `DELETE /suppliers/{id}` | `suppliers.manage` | If-Match, R13 |

**Purchase requests**
| Endpoint | Permission | Notes |
|---|---|---|
| `GET /purchases` | `procurement.view` | paged; `q`, `kind`, `projectId`, `supplierId`, `priority`, `stage` (current), `state` = `open`/`completed`/`incoming`/`awaiting-quotes`/`awaiting-receipt`/`delayed` |
| `GET /purchases/{id}` | `procurement.view` | everything + computed values + ETag |
| `POST /purchases` | `procurement.manage` | standalone or supply: `{ title, quantity, unit, priority, materialId?, warehouseId? }` |
| `PUT /purchases/{id}` | `procurement.manage` | title, quantity, unit, priority, warehouse, ETA, revised ETA. If-Match |
| `DELETE /purchases/{id}` | `procurement.manage` | If-Match, R11 |
| `PUT /purchases/{id}/stages/{key}` | `procurement.manage` | `{ done, date?, startDate?, note }`. If-Match, R3–R5, R9, R10 |
| `POST /purchases/{id}/contacts` | `procurement.manage` | If-Match |
| `PUT /purchases/{id}/contacts/{contactId}` | `procurement.manage` | If-Match |
| `DELETE /purchases/{id}/contacts/{contactId}` | `procurement.manage` | If-Match |
| `POST /purchases/{id}/quotes` | `procurement.manage` | If-Match, R6 |
| `PUT /purchases/{id}/quotes/{quoteId}` | `procurement.manage` | If-Match, R7 |
| `DELETE /purchases/{id}/quotes/{quoteId}` | `procurement.manage` | If-Match, R7 |
| `PUT /purchases/{id}/mcdm` | `procurement.manage` | `{ criteria[], scores{} }`. If-Match, R8 |
| `POST /purchases/{id}/quotes/{quoteId}/choose` | `procurement.manage` | If-Match, R7 |
| `PUT /purchases/{id}/quality` | `procurement.manage` | `{ result, correctiveAction }`. If-Match, R14 |
| `GET /inventory/supply-suggestions` | `inventory.view` | R15 |

**Changed in earlier parts**
- `PUT /nodes/{id}/decision` (03) opens/removes the component request (R2) and returns its id.
- Component and project deletes handle requests (R12).
- Stock movements show `supplierId` and `purchaseId`.

## 6. Seed (development, `Seed:Demo`)
- The 9 suppliers of `catalog.seed.ts`.
- The ~21 component requests of `procurement.seed.ts` at their stages (0–10 done), with contacts, quotes (2–3 each),
  MCDM scores, chosen quotes, ETAs, one failed quality, priorities. Completed ones get **no** new receipt movement
  (stock stays as part 05's demo), like earlier demo links.

## 7. Acceptance scenarios
1. `procurement.view` reads; writes → 403. `suppliers.manage` alone can't edit requests.
2. Deciding a component **buy** opens PR-YYYY-NNN with the lot size; back to **make** with no stage done removes it; with a stage done keeps it (R2).
3. Completing stage 3 before stage 2 → 422; reopening stage 2 while 3 is done → 422 (R3).
4. RFQ without contacts, options without quotes, MCDM without a chosen quote → 422 with the reason (R4).
5. A quote marks its supplier's contact replied (R6); choosing it sets supplier and price; editing its price updates the request (R7).
6. MCDM: scores and ranks match the weighted sum (R8).
7. Full flow to warehouse receipt: stock of the purchased card rises by the quantity at the chosen price, movement linked to supplier and request; the component's purchase price updates (R9). Reopening receipt → 422 (R10).
8. Receipt with quality failed → 422 (R4).
9. Supply request for a low card → received into that card and warehouse (R9); suggestions list it with its open request (R15).
10. Deleting a started request → 409 (R11); deleting a component with an unstarted request removes it (R12); supplier in use → 409 (R13).
11. Stale ETag → 412; changes audited.
12. `dotnet test` green; endpoints under "Procurement" in `/docs`.

## 8. Decisions
**Need your opinion:**
- **R2 in the same transaction as the decision** (not an after-commit event), so a buy decision never exists without its request. The `SourcingDecided` event stays for later listeners.
- **R4 warehouse receipt needs a destination warehouse on the request.** The front end falls back to a fixed "purchased parts" warehouse; we have no fixed one, so the request carries it (set any time before receipt).
- **R10 receipt can't be reopened.** The front end allows it but doesn't take the stock back; we refuse to keep stock and history consistent.

All three were approved as written.

**My calls (correct me if needed):**
- One aggregate with one ETag (stages, contacts, quotes, MCDM), like the front end's single record.
- MCDM matrix stored as jsonb on the request (criteria + scores), it is always read and written whole.
- The chosen quote is stored (`chosen_quote_id`), not guessed from the supplier: one supplier can have two quotes.
- A **received request is frozen**: every change (including price, quotes, quality, edit) is refused with `Purchase.Received`, not only reopening the receipt.
- Removing the last contact or quote, or the chosen quote, is refused (`Purchase.StageBlocked`) while the stage that relies on it is done; a quality result cannot be cleared while the quality stage is done.
- A date, start date or note sent as `null` on a stage keeps the stored value (so clients can send only `done`).
- A component request starts without a warehouse; the buyer sets it before the receipt (R4). The receipt goes to the request's warehouse, on the shelf the card already uses there (else no shelf).
- A new purchased card gets category `PRC` ("purchased parts") when that option exists, cost method average, no margin. If the component code already belongs to a card that is not a purchased part: `409 Purchase.CardCodeTaken`.
- Contacts and quotes come back ordered by creation, so the item just added is the last one in the list.
- `GET /inventory/supply-suggestions` lists all cards below their minimum with their open request (`openRequestId`); the client decides whether to hide the ones that have one.
- The seeded demo components take the "purchased parts" warehouse (`WH-PRC`) as their destination.

## 9. Out of scope
- Stage attachments (part 09), custom fields on suppliers/requests (part 08).
- Cost and progress roll-up of the project (needs purchase progress; a later "insights" part).
- Supplier performance analytics.
