# Part 08: Custom fields — spec

> Phase 0 of the [pipeline](../MODULE-PIPELINE.md). Status: **delivered** (spec approved 2026-11-27, decisions in §8 as approved).
> Tests: `tests/Erp101.Domain.UnitTests/CustomFields/CustomFieldsTests.cs` and `tests/Erp101.IntegrationTests/CustomFields/CustomFieldsTests.cs`. Examples: `docs/http/08-custom-fields.http`.
> Written in English (as parts 06 and 07).
> Reference: `frontend/src/app/domain/models/custom-field.ts`, `application/state/custom-field.store.ts`, `features/admin/custom-fields/*`,
> `shared/ui/custom-fields/custom-fields-form.ts`, `infrastructure/seed/{access,seed-data}.seed.ts`, and the five screens that show the fields.

## 1. Goal
- **Definitions** (admin): per entity, a label, a type, required, options (lists), placeholder, unit, order, active, shown as a list column.
- **Values**: each record of the five entities carries a `customFields` object `{ "<definition id>": value }`, read with the record and
  saved with its ETag.
- Types: `text`, `textarea`, `number`, `date`, `select`, `multiselect`, `checkbox`, `url`.
- Entities: `bom-node`, `supplier`, `purchase`, `material`, `operation`.

## 2. Tables
| Table | Columns | Constraints |
|---|---|---|
| `custom.field_definitions` | `id`, `entity`, `label`, `type`, `required`, `options` (text[]), `placeholder`, `unit`, `position`, `active`, `show_in_list` + stamps + `xmin` | (`entity`, `label`) unique; options only for select/multiselect |
| `custom_fields` jsonb column on `bom.nodes`, `procurement.suppliers`, `procurement.purchase_requests`, `inventory.materials`, `production.operations` | `{}` by default | object |

Values live on the record (one jsonb column each), so a record's ETag covers them and the audit log records their changes.

## 3. Permissions
| Operation | Permission |
|---|---|
| Read definitions | any signed-in user (forms need them) |
| Create / edit / reorder / delete definitions | `admin.fields` |
| Read a record's values | that record's view permission: component `projects.view`, supplier and purchase `procurement.view`, card `inventory.view`, operation `production.view` |
| Save a record's values | that record's edit permission: component `bom.edit`, supplier `suppliers.manage`, purchase `procurement.manage`, card `inventory.manage`, operation `routing.edit` |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| F1 | Label 1–100, unique per entity; options 1–50 distinct, each 1–100, only for select/multiselect (and required for them) | 400 / 409 `CustomField.LabelTaken` |
| F2 | A new definition goes last in its entity; reorder takes the entity's full list of ids | 400 |
| F3 | **The type and the entity never change** after creation (stored values stay valid) | — |
| F4 | Deleting a definition keeps the values already stored in records (not shown, not validated); deactivating hides it from forms | — |
| F5 | Saving values: keys must be active definitions of that entity; values are checked by type — text ≤ 500, textarea ≤ 4000, number, date `yyyy-MM-dd`, select = one option, multiselect = distinct options, checkbox true/false, url absolute http(s) ≤ 500; `null` or empty clears | 400 `CustomField.InvalidValue` / `CustomField.UnknownField` |
| F6 | Saving values: every **active required** field must have a value | 400 `CustomField.Required` (lists the labels) |
| F7 | Saving replaces the values of the entity's active definitions (a field left out is cleared); values of deleted or deactivated definitions are kept as they are | — |
| F8 | Saving needs the record's ETag (If-Match) and returns the new one | 412 |

## 5. Endpoints (`/api/v1`)
| Endpoint | Who | Notes |
|---|---|---|
| `GET /custom-fields?entity=&active=` | signed in | ordered; `active=true` for forms |
| `GET /custom-fields/{id}` | signed in | + ETag |
| `POST /custom-fields` | `admin.fields` | F1, F2 |
| `PUT /custom-fields/{id}` | `admin.fields` | label, required, options, placeholder, unit, active, showInList. If-Match, F1, F3 |
| `DELETE /custom-fields/{id}` | `admin.fields` | If-Match, F4 |
| `PUT /custom-fields/order` | `admin.fields` | `{ entity, ids[] }`, F2 |
| `GET /custom-fields/values/{entity}/{id}` | the record's view permission | `{ values, missing[] }` + the record's ETag |
| `PUT /custom-fields/values/{entity}/{id}` | the record's edit permission | `{ values }`. If-Match of the record, F5–F8; returns `{ values, missing[] }` + the record's new ETag |

**Changed in earlier parts:** the detail responses of components, suppliers, purchase requests, cards and operations, and the list items of
suppliers and cards (the screens that show field columns), gain `customFields`.

## 6. Seed (`Seed:Demo`)
The 10 definitions of `access.seed.ts` (4 component, 2 supplier, 2 purchase, 1 card, 1 operation) and the front end's values: every
supplier's tax number and payment terms, and the material grade / approved / finish of components that use the steel, stainless,
aluminium and C45 cards.

## 7. Acceptance scenarios
1. Any user reads definitions; only `admin.fields` writes them (403 otherwise).
2. Create each type; duplicate label → 409; select without options → 400; reorder changes positions; type can't change (F1–F3).
3. Save values on each of the five entities with its own permission (another permission → 403); the record's ETag changes; values come back in its detail (F8).
4. Wrong values per type → 400 with the label; unknown key → 400; missing required → 400 with labels; null clears (F5, F6).
5. A deactivated field is not required; a deleted field's stored value stays in the record untouched (F4, F7).
6. Stale ETag → 412; definition and value changes audited; `dotnet test` green; endpoints under "Custom fields" in `/docs`.

## 8. Decisions
**Approved as written:**
- One values endpoint for all five entities (`PUT /custom-fields/values/{entity}/{id}`) instead of adding `customFields` to each entity's own create/update. The client saves the record, then its fields.
- Required fields are checked when values are saved, not when the record is created. `GET .../values/{entity}/{id}` returns `missing[]` so screens can flag records.
- Type and entity are fixed after creation; deleting a definition keeps the stored values hidden (as the front end).

**My calls:** values keyed by definition id (as the front end); a received (frozen) purchase request can still have its custom values edited
(they are descriptive); `options` stored as a text array; keys of deactivated definitions are refused on save and their stored values kept.

## 9. Out of scope
Searching/filtering lists by custom values; custom fields on other entities; file-type fields (part 09).
