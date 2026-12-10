# Part 18: Component folders and in-app file viewers (extends Files) — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Owner's direction (2026-12-10): a component's files are kept in folders the
> user makes (a tree, files inside), not in three fixed sections; every file opens inside the app, and Word/Excel files can be edited there.
> Decisions: one tree per component; no folder template; OnlyOffice Document Server for Office editing; DWG is converted to DXF on the server.
> Purchases, tasks, materials and stock movements keep their files exactly as today.

## 1. Goal
On the component page the card **ملفات التصميم CAD وملفات الجودة** becomes a folder browser: a tree on the side, the open folder's
sub-folders and files in the main pane, a breadcrumb, **فولدر جديد هنا** and **رفع ملفات**. A click on a file opens it in a viewer page:
PDF, pictures, text, DXF, DWG (through a DXF copy), STEP/IGES 3D models; docx/xlsx/pptx open in OnlyOffice and can be edited and saved.

## 2. Data
New table `files.folders`:

| Column | Type | Notes |
|---|---|---|
| `id` | uuid | key |
| `owner_type` | varchar(20) | `bom-node` only (check constraint), kept so other owners can follow later |
| `owner_id` | uuid | the component |
| `parent_id` | uuid null | FK → `files.folders(id)`, restrict; null = top level |
| `name` | varchar(120) | |
| audit, soft-delete columns + `xmin` version | | as every `AuditableEntity` |

Unique index `(owner_id, parent_id, lower(name))` where `is_deleted = false` (a null parent counts as one value: `NULLS NOT DISTINCT`).
Index `(owner_type, owner_id)`.

`files.attachments` gains:

| Column | Type | Notes |
|---|---|---|
| `folder_id` | uuid null | FK → `files.folders(id)`, restrict; null = the component's top level. Check: only `owner_type = 'bom-node'` may have one |
| `preview_status` | varchar(10) | `none`, `pending`, `ready`, `failed` (default `none`) |
| `preview_key` | varchar(220) null | the object key of the DXF copy of a DWG |

Index `(owner_id, folder_id)`.

**Existing data (migration `ComponentFolders`)**: for every component with files, one folder per old section that has files —
`رسم ثنائي الأبعاد` (drawing2d), `نموذج ثلاثي الأبعاد` (model3d), `استمارة مراقبة الجودة` (quality), `مستندات` (document) — and each file
moves into the folder of its kind. Pictures (`image`) stay outside folders. Existing DWG files get `preview_status = pending`, so they are
converted after the deploy. No file, size or object key changes.

## 3. Endpoints
All under `/api/v1`, signed in. Folder `version` = ETag.

| Method | Route | Permission | Result |
|---|---|---|---|
| GET | `folders?ownerType=bom-node&ownerId=` | view (D8) | 200 `[{ id, parentId, name, folderCount, fileCount, version }]`, by name |
| POST | `folders` | edit | body `{ ownerType, ownerId, parentId?, name }` → 201 + ETag + Location |
| PATCH | `folders/{id}` | edit, `If-Match` | body `{ name }` → 200 + ETag |
| POST | `folders/{id}/move` | edit, `If-Match` | body `{ parentId? }` → 200 + ETag |
| DELETE | `folders/{id}` | edit, `If-Match` | 204; removes the folder, its sub-folders and their files |
| POST | `files` | edit | as today, plus optional `folderId`; `kind` may be left out for `bom-node` (D5) |
| GET | `files?ownerType&ownerId&folderId&all` | view | as today; for `bom-node` without `all=true` only the given folder (none = top level) |
| GET | `folders/summary?ownerIds=a,b,…` | view (each) | 200 `[{ ownerId, folderCount, fileCount }]` — top-level counts per component (D10), at most 200 ids |
| POST | `files/{id}/move` | edit, `If-Match` | body `{ folderId? }` → 200 + ETag |
| GET | `files/{id}/preview` | view | the DXF copy of a DWG (`application/dxf`, attachment, `nosniff`); 404 `File.NoPreview` until ready |
| POST | `files/{id}/office/session` | view | 200 the OnlyOffice editor config, signed (O1) |
| GET | `files/{id}/office/content?t=` | token only | the bytes, for the document server |
| POST | `files/{id}/office/callback?t=` | token only | OnlyOffice save callback → `{ "error": 0 }` |

File responses gain `folderId` and `previewStatus`.
Errors: 400 `Folder.InvalidName` / `Folder.TooDeep`, 404 `Folder.NotFound`, 409 `Folder.NameTaken` / `Folder.Cycle` / `Folder.TooMany` /
`File.TooMany`, 400 `Folder.WrongOwner` (moving between components), the usual 412/428, 401/403.

## 4. Rules
| # | Rule |
|---|---|
| D1 | A folder name is trimmed, 1–120 characters, without `/ \ : * ? " < > \|` and control characters; unique among its siblings ignoring case. Depth ≤ 10; ≤ 300 folders per component. |
| D2 | A component file sits in one of its folders or at its top level. At most 100 files per folder (and at the top level). Other owners keep A2 (100 per owner/stage). |
| D3 | A folder never moves into itself or one of its sub-folders. A file or folder only moves inside the same component. |
| D4 | Deleting a folder deletes its sub-folders and all their files; the stored objects go after the commit (A6). |
| D5 | When `kind` is left out for a component file, the server takes the first kind among drawing2d, model3d, quality, document whose stored list (F3) holds the extension; if none does, 400 `File.ExtensionNotAllowed` with all allowed extensions. |
| D6 | Existing files move into folders as in §2; nothing is lost and no download changes. |
| D7 | Deleting a component (or project) deletes its folders with its files (extends A4). |
| D8 | View = `projects.view` (or the procurement read of spec 11 T3); change = `bom.edit` — the same as component files today. |
| D9 | Folder changes are sent live (topic `projects`, entity `folder`, ids only), after commit. Every change is audited. |
| D10 | **Component folders follow the product tree** (owner's direction 2026-12-10). The file tree of a project is its product tree: every component is an automatic folder named after it (code + name), holding its sub-components (automatic folders) and then its own folders and files. Automatic folders are not stored: they appear, change and disappear with the component, and cannot be renamed, moved or deleted by hand; files and user folders cannot be moved from one component to another (D3). On a component page the tree opens at the product's root with the path down to that component expanded (e.g. ATL-200 › النظام الهوائي › وحدة معالجة الهواء FRL); the user can browse up to parents and down to sub-components; create, upload and edit act on the component whose folder is open, with that component's rights (D8). |
| V1 | A DWG upload is stored as is and marked `pending`. A background worker converts it with LibreDWG (`dwg2dxf`, 60 s limit), stores the DXF at `<storage key>.dxf` and marks the file `ready`, or `failed` (logged; the original stays downloadable). Restart-safe: pending rows are taken with `FOR UPDATE SKIP LOCKED`. Deleting the file deletes the copy too. |
| V2 | Bytes are still served as an attachment with `nosniff` (A5). The browser fetches them with the user's token and draws them itself; nothing is shown inline by the server. |
| V3 | Viewers by extension: pdf → browser PDF view; png/jpg/jpeg/webp/gif → picture; txt/csv → text; dxf, and dwg when ready → 2D drawing view; step/stp/iges/igs → 3D view (rotate, zoom, fit); docx/xlsx/pptx/odt/ods/odp → OnlyOffice; anything else (sldprt, sldasm, zip …) → file card + download. |
| O1 | An Office session is opened by the API: mode `edit` for a caller with change rights (D8) and an editable type, else `view`. The config is signed with the shared OnlyOffice secret; `document.key` = `<file id>-<version>`; the document and callback URLs carry a token signed by the API, valid 10 hours, bound to the file — never the user's own token. |
| O2 | The callback checks the OnlyOffice signature and the token. On status 2 or 6 it downloads the edited file **only from the configured document server address** (anything else is refused), replaces the stored object, updates the size, and the row's version changes (audited, sent live as `attachment updated`). Other statuses only answer `{ "error": 0 }`. |
| O3 | Editing never changes the file name, kind or folder. The 50 MB limit (A2) applies to the saved result. |

## 5. Deployment
- The API images install `libredwg-tools` (provides `dwg2dxf`).
- OnlyOffice Document Server runs as its own container (`onlyoffice/documentserver`, pinned tag, JWT on, secret from `.env`, about 4 GB RAM),
  reached by the browser through the reverse proxy at `/office/`, and reaching the API on the internal network.
- Settings: `OnlyOffice:Enabled`, `OnlyOffice:JwtSecret`, `OnlyOffice:DocServerInternalUrl`, `OnlyOffice:ApiInternalUrl`.
  With `Enabled = false` Office files fall back to download and `office/session` answers 404.

**Deploy steps (as built)**
- *libredwg*: `libredwg-tools` is **not** in Ubuntu 24.04, the base of `mcr.microsoft.com/dotnet/aspnet:10.0`. Both Dockerfiles therefore build `dwg2dxf` from the
  pinned LibreDWG release (0.15, SHA-256 checked) in a `libredwg` stage and copy the one static binary to `/usr/local/bin/dwg2dxf`. `Files:DwgConverterPath` (default `dwg2dxf`),
  `Files:DwgPreviewEnabled` (default true) and `Files:DwgConverterTimeoutSeconds` (default 60) tune it.
- *Multi-container (`docker-compose.prod.yml`)*: set `OFFICE_JWT_SECRET` in `.env` (32+ random characters; the stack refuses to start without it). The `office` service
  (`onlyoffice/documentserver`, pinned tag) has no published port; Caddy proxies `/office/*` to `office:80` with the prefix stripped and `X-Forwarded-Host: <host>/office`, which is how the
  document server learns its public address. The API gets `OnlyOffice__*` (internal URLs `http://office` and `http://api:8080`, `DocServerPublicUrl = https://$API_DOMAIN/office`; with
  `docker-compose.internal.yml` the published port is part of it). Caddy now sends `X-Frame-Options: SAMEORIGIN` and `frame-ancestors 'self'` because the editor is a same-origin iframe.
- *All-in-one (`docker-compose.allinone.yml`)*: the Office editor is opt-in (profile `office`): `APP_OFFICE_JWT_SECRET=... docker compose -f docker-compose.allinone.yml --profile office up -d`.
  The container's web server proxies `/office/*`, and in HTTPS mode also serves the two Office links of the API on plain `:8000` (the document server cannot verify the local certificate).
  `APP_OFFICE_PUBLIC_URL` overrides the address the browser uses (default `http://localhost:$APP_HTTP_PORT/office`, or `https://$APP_DOMAIN:$APP_HTTPS_PORT/office`).
- *Callback address*: behind the proxy the document server puts its **public** address in the save callback. `OnlyOffice:DocServerPublicUrl` names it; a download from there is made from
  `DocServerInternalUrl` instead (O2 still refuses every other address). Leave it empty when the callbacks already carry the internal address.

## 6. Front end
- Component page: the files card becomes the folder browser (tree rooted at the product with automatic component folders — D10, breadcrumb, folder cards "N مجلد · N ملف", file rows with type icon, size,
  uploader, date; create, rename, move, delete; drag files from the computer into a folder; drag a file or folder onto a tree folder to move it).
  Read-only without `bom.edit`.
- Viewer page `projects/:projectId/items/:nodeId/files/:fileId`: header (name, back to the folder, download, previous/next in the folder) and
  the viewer of V3. Heavy viewers (3D, DXF, OnlyOffice) load only when opened.
- The upload box accepts the union of all stored lists on the component page; other screens are unchanged.

## 7. Tests
Domain: folder name rules, depth, cycle; kind inference (D5).
API (`tests/Erp101.IntegrationTests/Files`): folder create/rename/move/delete with ETags (201, 200, 204, 409 name taken, 409 cycle, 400 wrong
owner, 412/428, 403 without `bom-edit`); upload into a folder, per-folder limit, kind left out; list by folder; file move; deleting a folder
removes its files and objects; deleting a component removes its folders; the D6 migration on seeded data; DWG worker with a fake converter
(pending → ready / failed, preview 404 then 200); Office session config (edit vs view), content with a bad token 401, callback saving a new
version from the allowed address and refusing any other address.
Front end: folder store, file-drop union, viewer choice by extension; Playwright `e2e/files.spec.ts` rewritten for folders.

## 8. Out of scope
File versions/history (a save replaces the file), per-folder permissions, folders for purchases/tasks/materials/movements, SolidWorks viewing,
folder templates.
