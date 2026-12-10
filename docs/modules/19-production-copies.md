# Part 19: Project templates and production copies, and the component's current version (extends Projects, BOM and spec 13) — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Owner's direction (2026-12-10): everything on the projects page is a **template**.
> Sending a template to production takes an independent copy of the whole project, which appears on a new page **قيد الإنتاج**.
> In the copy, every component that has versions is marked (a dot badge), and the component page lets the user manage its versions and
> choose its current version.
> Decisions: the whole project is copied (not a branch); a template can be copied many times; a copy is independent of its template
> (it only remembers where it came from); the copy carries all versions and the versions are chosen afterwards, per component;
> copied codes get a **new prefix** the user types (RADP-4.3.4 → PRD1-4.3.4); existing projects become templates, and new contracts are
> signed on production copies only. Lifts the "copying a tree between projects" exclusion of [03-bom.md §9](03-bom.md).

## 1. Goal
- `/projects` lists templates only, exactly as today.
- A template's page gets **إرسال للإنتاج**: a dialog asks for the copy's project code (its prefix becomes the prefix of every component
  code), name, production quantity and due date, then shows what will be copied. On confirm the copy is made and the user lands on it.
- A new sidebar entry **قيد الإنتاج** (`/production-projects`) lists the copies with the template each came from. A copy opens with the
  same project, tree and component pages as a template, marked **نسخة إنتاج من RADP-A102**.
- In a copy (and in a template), components with versions show a dot badge **متغير · N إصدارات**; the component page has a **الإصدارات** card
  with the versions and a **الإصدار الحالي** select.

## 2. Data
`org.projects` gains:

| Column | Type | Notes |
|---|---|---|
| `kind` | varchar(12) | `template` or `production` (check constraint), default `template` |
| `source_project_id` | uuid null | FK → `org.projects(id)`, `ON DELETE SET NULL`. Set only on production copies |
| `copy_number` | int null | 1, 2, … per template, set only on production copies |

Index `(kind)`, unique `(source_project_id, copy_number)`.

`bom.nodes` gains:

| Column | Type | Notes |
|---|---|---|
| `current_version_id` | uuid null | FK → `bom.node_versions(id)`, `ON DELETE SET NULL`. Null for fixed/unclassified components |

**Existing data (migration `ProductionCopies`)**: every project becomes `template`; every variable component gets its highest-numbered active
version as current. Existing production orders, models and serial units stay where they are.

## 3. Endpoints
All under `/api/v1`, signed in.

| Method | Route | Permission | Notes / result |
|---|---|---|---|
| GET | `projects?kind=template\|production` | `projects-view` | as today plus `kind`, `sourceProjectId`, `sourceCode`, `copyNumber`; `kind` defaults to `template` |
| GET | `projects/{id}/production-copy/preview?code=` | `projects.manage` (the existing create key) | 200 `{ nodeCount, variableCount, versionCount, impactCount, fileCount, fileBytes, operationCount, prefix, conflicts: [code] }` — dry run, nothing saved |
| POST | `projects/{id}/production-copies` | `projects.manage` (the existing create key) | body `{ code, name, productionQuantity, dueDate }` → 201 + ETag + Location of the new project, body below |
| PUT | `nodes/{id}/current-version` | `bom-edit`, `If-Match` | body `{ versionId }` → 200 + ETag, the node |

Copy response: `{ id, code, copyNumber, nodeCount, variableCount, versionCount, fileCount, operationCount, version }` (`version` is the new project's ETag value, also sent as the `ETag` header).
`GET projects/cards` takes `kind` too (default `template`) and each card adds `kind`, `sourceProjectId`, `sourceCode`, `copyNumber`.
Delivery notes: T10's "project copied" entry on the template is not written (the copy's own insert audit row carries `source_project_id` and `copy_number`), so a copy never changes the template's ETag; `BomNode.NotVariable` keeps its existing status 422.

Changed responses:
- `GET projects/{id}` adds `kind`, `sourceProjectId`, `sourceCode`, `copyNumber`.
- `GET nodes/{id}` adds `currentVersionId`, `currentVersionCode`, `activeVersionCount`.
- `GET projects/{id}/tree` (each node) adds `variability`, `activeVersionCount`, `currentVersionCode`.
- `GET projects/{id}/items` adds `currentVersion` (code or null).
- `GET nodes/{id}/versions` adds `current: bool` on each version.

Errors: 404 `Project.NotFound`; 400 `Project.NotTemplate` (copying a copy); 409 `Project.CodeTaken` (P2); 400 `Project.InvalidCode`;
409 `BomNode.CodesTaken` with the conflicting codes; 400 `Project.CopyTooLarge`; 400 `Contract.TemplateProject` (signing a contract on a
template); 400 `NodeVersion.NotCurrentCandidate`; 400 `BomNode.NotVariable`; 503 `File.StorageUnavailable` (nothing saved); 412/428, 401/403.

## 4. Rules
| # | Rule |
|---|---|
| T1 | **Kinds.** A project is a template or a production copy. New projects (create endpoint) are templates. The kind never changes. |
| T2 | **Copy source.** Only a template can be copied, any number of times. Each copy gets the next `copy_number` of its template. |
| T3 | **Codes.** The user types the copy's project code (P2 rules, unique). Its part before the first `-` is the **new prefix**, and must differ from the template's prefix. Every component code `<old prefix>-<rest>` becomes `<new prefix>-<rest>`; the root takes the project code (B1). A code not starting with the old prefix becomes `<new prefix>-<code>`. All codes stay unique system-wide (B4); any collision is refused with the full list, nothing saved. |
| T4 | **What is copied**: the project's name (as typed), customer and program; the whole tree with every component's fields (name, description, discipline, owner, quantity, unit, make/buy decision, purchase price, custom fields, materials); the classification; all versions with the **same numbers**, descriptions, materials, retired flags and the current version (version codes follow the new node codes); every impact with its description and every compatibility pair mapped to the copied versions; component folders and files (all kinds, the picture included — bytes copied to new storage keys, a ready DWG preview copied, a pending one queued again); operation groups and routing operations (plan, location, inputs, consumables, custom fields), with inputs mapped to the copies. |
| T5 | **Not copied**: progress, actual hours, completion, QC and rework state, posted consumables (the copied route starts fresh); used flags (start false); models and serial units; production orders and model configurations; tasks; purchase requests and quotes; stock reservations and movements; the audit history. |
| T6 | **Independent.** After the copy nothing links the two but `source_project_id`: changing or deleting the template never touches its copies, and the reverse. Deleting a template only clears `source_project_id` (P6 still applies). |
| T7 | The copy's status starts as `Active` (قيد التنفيذ); its due date and production quantity are the ones typed. |
| T8 | **One transaction**: all rows or none. Stored objects are copied before the commit and removed again if it fails. Limits: 5 000 components, 5 GB of files (400 `Project.CopyTooLarge`). |
| T9 | **Contracts** (spec 13 wizard, production orders) can be signed only on production copies (400 `Contract.TemplateProject`). Existing orders on templates stay valid and can still be run, cancelled and reported. |
| T10 | The copy is audited (one entry per created row, plus a `project copied` entry on the template) and sent live on topic `projects`. |
| K1 | **Current version.** A variable component has exactly one current version, one of its own active versions. Becoming variable makes `v1` current (C1). Going back to fixed clears it. Retiring or deleting the current version makes the highest-numbered remaining active version current. |
| K2 | The current version is the default suggestion of the contract wizard when it is compatible with the picks; otherwise the existing suggestion applies. It never overrides the user's pick. |
| K3 | Changing the current version is audited, sent live (topic `projects`, entity `node`) and bumps the node's version (ETag). |

## 5. Front end
- **Sidebar**: under المنصة والتخطيط, below المشاريع وشجرة المنتج, a new entry **قيد الإنتاج** → `/production-projects` (same permission as projects).
- `/projects`: unchanged, lists templates. `/production-projects`: the same list with columns for the template (`sourceCode`) and copy number.
- Project page: a badge **قالب** or **نسخة إنتاج من RADP-A102 · #2** (link to the template). Templates get **إرسال للإنتاج** (with
  `projects-create`); the dialog has code, name (default "<template name> — إنتاج N"), quantity, due date, the preview counts and conflicts,
  and **نسخ للإنتاج**. After success: a toast "تم إنشاء نسخة الإنتاج: N مكوّن، منها M فيها إصدارات" and navigation to the copy.
- **توقيع عقد** is shown on production copies only; on a template the configuration page says that contracts are signed on production copies.
- **Dot badge** `badge badge--accent badge--dot` "متغير · N إصدارات" (current version code in its tooltip) on tree cards, the component header
  and the sub-components list.
- **الإصدارات card** on the component page: the versions (code, description, badges مسحوب / مستعمل / **الحالي**), add, edit, retire/restore,
  delete; the **الإصدار الحالي** select (active versions only); a link to الإصدارات والمواءمة for impacts and the matrix. A fixed or
  unclassified component shows a short note and a **صنّفه متغير** button.
- Items page: the current version is bold in the versions column.

## 6. Tests
Domain: T3 code mapping; K1 transitions.
API (`tests/Erp101.IntegrationTests/Organization/ProductionCopyTests.cs`, `Bom/VersioningTests.cs`):
- preview counts and conflicts; copy → 201, new project is `production` with `source_project_id` and `copy_number` 1 then 2;
  codes remapped and unique; fields, materials, custom fields, classification, versions (numbers, current), impacts and matrix, folders, files
  (new keys, readable bytes), picture, route (no progress) copied; models, tasks, purchases, orders not copied; template unchanged.
- copying a copy 400, taken project code 409, same prefix 400, colliding node codes 409, storage failure 503 with nothing saved, 403.
- list by kind; deleting the template clears `source_project_id`.
- contract on a template 400, on a copy 201; old orders on templates still readable.
- current version: set 200 + ETag, wrong node / retired 400, fixed 400, 412/428, 403; retiring the current moves it; wizard suggestion (K2).

## 7. Out of scope
Copying a single branch, keeping copies in sync with their template, turning a copy back into a template, choosing what to leave out.
