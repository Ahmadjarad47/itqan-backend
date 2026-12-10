# Part 17: Allowed file types (extends Files) — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Owner's direction (2026-12-10): "let me decide from the dashboard" — the allowed
> extensions of each file kind are set by an administrator, not in code (e.g. to accept CAD assembly files such as `sldasm`).

## 1. Goal
The extensions accepted for each attachment kind (spec 09, A1) are stored in the database and edited from the admin screen
**أنواع الملفات**. Uploads and the upload box on every screen follow the stored lists at once.

## 2. Data
Table `files.file_type_rules`, one row per kind:

| Column | Type | Notes |
|---|---|---|
| `id` | uuid | key |
| `kind` | varchar(20), unique | `drawing2d`, `model3d`, `quality`, `document` (never `image`) |
| `extensions` | text[] | lower case, no dot |
| audit columns + `xmin` version | | as every `AuditableEntity` |

Seeded (migration data) with today's lists: drawing2d `pdf dxf dwg`, model3d `step stp iges igs sldprt`, quality `pdf docx xlsx`,
document `pdf docx xlsx png jpg zip`. The component picture (`image`, spec 10) keeps its fixed rules (png/jpg/jpeg/webp + content check).

## 3. Endpoints
| Method | Route | Permission | Result |
|---|---|---|---|
| GET | `/api/v1/files/types` | any signed-in user | 200 `[{ kind, label, extensions[], version }]` in kind order |
| PUT | `/api/v1/files/types/{kind}` | `admin.fields` | body `{ extensions: string[] }`, `If-Match` required; 200 the row + ETag |

Errors: 400 `FileType.InvalidExtension` / `FileType.Empty` / `FileType.TooMany` / unknown kind, 404 `FileType.NotFound` (`image` or not seeded),
409/412/428 the usual If-Match results, 401/403.

## 4. Rules
| # | Rule |
|---|---|
| F1 | An extension is trimmed, lower-cased and loses a leading dot; then it must match `^[a-z0-9]{1,15}$`. |
| F2 | A list has 1 to 50 extensions; duplicates are dropped (first kept, order kept). |
| F3 | An upload of kind K is accepted only if its extension is in K's stored list (replaces the fixed list of A1). |
| F4 | Files already uploaded stay, even when their extension is later removed. |
| F5 | Every extension is still stored and downloaded as before: types outside the known list are served as `application/octet-stream`, as an attachment, never shown inline. |
| F6 | Editing is audited like every other change. |

## 5. Front end
- `/admin/file-types` (**أنواع الملفات**, `admin.fields`, menu under الإدارة): one card per kind with its extensions as removable chips, an input to
  add one (Enter or comma), Save per card (If-Match), Arabic error messages.
- The upload box (`app-file-drop`) reads the stored lists (loaded once, refreshed after a save) and keeps the built-in lists only as a fallback.

## 6. Tests
Domain: normalising and the F1/F2 errors. API (`tests/Erp101.IntegrationTests/Files`): GET lists four kinds; PUT 200 + new ETag, 400, 404 (image),
412 stale, 428 missing If-Match, 403 without `admin.fields`; an upload of `a.sldasm` as model3d is 400 before and 201 after adding `sldasm`.
Front end: store spec and the admin page spec.
