# Part 21: Station operations and building a component's route from a production line — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Owner's request (2026-12-12): "when he picks the production line, the stations in
> it appear, then the operations done in each one as checkboxes (he may pick some or none), and he can cancel a station". Owner's choices:
> the picker is in the **component's route editor**, every station has its **own list of operations**, and cancelling a station **only leaves
> it out of this pick** (it stays on the line).
>
> Revision (same day): stations and their operations are **two tables**, each edited row by row — the operations in their own tab
> «عمليات المحطات» of the workstations screen — and the owner's sheet of standard stations is added to **every database** (§6).
>
> Status: **implemented, awaiting delivery approval.**

## 1. Goal
In a make component's route the planner presses **إضافة من خط إنتاج**, picks a line, sees its stations (each with its operations as
checkboxes), drops the stations he does not need, ticks the operations, and adds them all to the route in one step. The operations of every
station are kept in their own table, added, edited, reordered and deleted one by one.

## 2. Data
New table `production.station_operations`, its own aggregate (own version / ETag):

| Column | Type | Notes |
|---|---|---|
| id | uuid | |
| workstation_id | uuid | FK → workstations, cascade |
| order | int | position in the station's list, from 1 |
| name | varchar(150) | required |
| setup_minutes | numeric(18,4) | ≥ 0, default 15 |
| run_minutes_per_unit | numeric(18,4) | ≥ 0, default 30 |
| audit / soft-delete columns | | |

Indexed by `(workstation_id, order)` (not unique, so a move saves two rows in any statement order). Migration `StationOperations`.

## 3. Endpoints
| Method | Route | Body | Result | Permission |
|---|---|---|---|---|
| GET | `/api/v1/station-operations?workstationId=` | — | 200 `[{ id, workstationId, workstationCode, workstationName, order, name, setupMinutes, runMinutesPerUnit, version }]` by station code, then order | production.view |
| GET | `/api/v1/station-operations/{id}` | — | 200 one row (ETag) | production.view |
| POST | `/api/v1/station-operations` | `{ workstationId, name, setupMinutes?, runMinutesPerUnit? }` | 201, appended last on the station | routing.edit |
| PUT | `/api/v1/station-operations/{id}` (If-Match) | `{ workstationId, name, setupMinutes?, runMinutesPerUnit? }` | 200; another station = appended last there; minutes not sent stay | routing.edit |
| PUT | `/api/v1/station-operations/{id}/move` (If-Match) | `{ step: -1 \| 1 }` | 200; swaps with its neighbour, nothing at an end | routing.edit |
| DELETE | `/api/v1/station-operations/{id}` (If-Match) | — | 204 | routing.edit |
| POST | `/api/v1/station-operations/copy` | `{ workstationId, operationIds: [] }` | 201 the copies (S12) | routing.edit |
| GET | `/api/v1/workstations` | — | each row gains `stationOperationCount` | production.view |
| GET | `/api/v1/production/lines/{id}/stations` | — | 200 `[{ id, code, name, hourlyRate, operations: [...] }]`, stations by code | production.view |
| POST | `/api/v1/nodes/{nodeId}/operations/from-line` | `{ lineId, stations: [{ workstationId, operationIds: [] }] }` (Idempotency-Key) | 201 `[operation…]` the operations added | routing.edit |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| S1 | A station's operation has a name (≤ 150) and non-negative setup / run minutes (defaults 15 / 30), on an existing station. | 400 validation / 422 `StationOperation.WorkstationNotFound` |
| S2 | The line's stations come by code; the planner may reorder them in the dialog, and the request's order is the route's order. | — |
| S3 | For every station sent, in order, for every ticked operation, in the station's order: a new route operation, on the factory floor (`internal`), on that station, with the template's name and minutes, the station's price today as machine rate, sequence = last + 10, dates chained after the route's last operation (same as a new operation). | — |
| S4 | A station sent with **no** ticked operation (or with no operations defined) adds **one** operation named after the station. Cancelling a station = not sending it. | — |
| S5 | One request, one transaction. Added at the end of the route, so groups are never broken (L12). | — |
| S6 | The added operations are copies: changing or deleting a station's operation later never changes a route, so it is always deletable. | — |
| S7 | Only a make component has a route. | 422 `Operation.NotMakeComponent` |
| S8 | At least one station. | 422 `LineRoute.Empty` |
| S9 | Every station sent belongs to the line; the line exists. | 422 `LineRoute.StationNotInLine` / 404 `Line.NotFound` |
| S10 | Every operation id sent belongs to its station. | 422 `LineRoute.OperationNotInStation` |
| S12 | Operations of any station can be copied to a station (the station dialog «نسخ عمليات من محطة»): name and minutes, at the end of its list, in the source order; the originals stay. | 400 none / 404 `StationOperation.NotFound` / 422 `StationOperation.WorkstationNotFound` |
| S14 | A station operation name is unique within its station (case and spaces ignored), on create, rename and move to another station. A copy (S12) skips the names the target station already has (and repeated names among the sources) instead of failing, so it can return an empty list. Added 2026-12-16. | 409 `StationOperation.NameTaken` |
| S15 | A line of kind `external` (contractor, see part 12 L1b) builds its operations with `location = external`, `subcontractor` = the line name and a machine rate of 0. Added 2026-12-16. | — |
| S13 | A station that still has operations of its own (tab «عمليات المحطات») is not deleted: its operations are deleted or moved to another station first. Added 2026-12-14 after the standard stations were deleted twice on the client server. | 409 `Workstation.HasStationOperations` |

## 5. Tests
Domain: `StationOperation` create / update / move, no negative minutes. Integration: CRUD, move, If-Match 412 / 428, the count on the
stations list, `from-line` order and sequences, S4, S8–S10, a component that is not made, 403 without routing.edit, and the standard stations (§6).

## 6. Standard stations (owner's sheet, every installation)
`StandardStationsSeeder` runs at every start: it adds these stations (price 0, under no line) and their operations (15 / 30 min) when they are
missing. Rows have fixed ids, so what the user deletes never comes back; a station whose code is already used is skipped; the department is the
first whose name matches the station (e.g. «تشكيل», «تشغيل», «حرار», «سطح»), else the first department; with no department nothing is added yet.
«محطة التجليخ» of the sheet is skipped (empty); the grinding rows stay under the machining station as in the sheet.

| Code | Station | Operations |
|---|---|---|
| ST-FORM | محطة التشكيل | 16: القطع بالليزر … إزالة الإجهادات والتقويم بعد اللحام |
| ST-MACH | محطة التشغيل المؤتمت والآلي | 15: التفريز … إزالة الرايش وشطف الزوايا (Deburring) |
| ST-HEAT | محطة المعالجة الحرارية | 13: التقسية بالماء (التصليد) … التعتيق (Aging) |
| ST-SURF | محطة معالجة الأسطح | 14: ضرب بالرمل … التجفيف والتحميص بالفرن |

The full lists are in `src/Erp101.Infrastructure/Persistence/Seeding/StandardStations.cs`.
