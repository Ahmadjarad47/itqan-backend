# Part 09: Files and live updates — spec

> Phase 0 of the [pipeline](../MODULE-PIPELINE.md). Status: **delivered**.
> Written in English (as parts 06–08).
> Reference: `frontend/src/app/domain/models/attachment.ts` (kinds and extension rules), `shared/ui/file-drop/*`, and the screens that attach files:
> component detail, product card (spec files), purchase stages, stock receipts. The front end only kept file metadata; real storage and live
> updates are new here.

## 1. Goal
- **Files:** attach files to components, product cards, purchase stages, stock receipts and tasks. The bytes go to an **S3-compatible store** (SeaweedFS in compose; MinIO, AWS or any S3 works);
  PostgreSQL keeps the metadata. Upload, list, download, delete.
- **Live updates:** a **SignalR** hub pushes small "this changed" signals after a save, so open screens refresh without polling. It sends ids,
  never data; the client refetches with its own permissions.

## 2. Tables (schema `files`)
| Table | Columns | Constraints |
|---|---|---|
| `attachments` | `id`, `owner_type`, `owner_id`, `sub_key`, `kind`, `file_name`, `content_type`, `size`, `storage_key`, `uploaded_by` + stamps + `xmin` | `size` 1 to the limit; (`owner_type`, `owner_id`) indexed; `storage_key` unique |

- The owner is polymorphic (no foreign key); owner deletes remove their attachments (A4).
- Attachments are **outside the owner's ETag** (like task chat): uploading never changes the owner's version.
- Object key: `<owner_type>/<owner_id>/<attachment id>` in one bucket (`erp101`); the original name lives only in the metadata.

### Lists
| List | Values |
|---|---|
| Owner type | `bom-node`, `material`, `purchase`, `stock-movement`, `task` |
| Kind | `drawing2d`, `model3d`, `quality`, `document` |

`sub_key` is the purchase stage (`technical-info` … `warehouse-receipt`) for owner type `purchase`, and null for the others.

## 3. Permissions
| Owner type | See and download | Upload and delete |
|---|---|---|
| `bom-node` | `projects.view` | `bom.edit` |
| `material` | `inventory.view` | `inventory.manage` |
| `purchase` | `procurement.view` | `procurement.manage` |
| `stock-movement` | `inventory.view` | `inventory.manage` |
| `task` | its assignee, or `tasks.manage` | the same |

The caller's permission is checked in the handler (one endpoint serves every owner type), like the custom values endpoints.

## 4. Rules
| # | Rule | Error |
|---|---|---|
| A1 | The extension must be allowed for the kind: `drawing2d` pdf, dxf, dwg; `model3d` step, stp, iges, igs, sldprt; `quality` pdf, docx, xlsx; `document` pdf, docx, xlsx, png, jpg, zip. Kind defaults to `document`; kinds other than `document` are for components. Extension only, no content sniffing | 400 `File.ExtensionNotAllowed` |
| A2 | Size 1 byte to 50 MB (configurable, `Files:MaxBytes`); name 1–200 characters, no path separators; at most 100 attachments per owner (and stage) | 413 `File.TooLarge` / 400 `File.InvalidName` / 409 `File.TooMany` |
| A3 | The owner must exist (and the stage be valid for `purchase`); uploading stores the object first, then the row; if the row fails the object is removed | 404 `File.OwnerNotFound` |
| A4 | Deleting the owner deletes its attachments: component or project (parts 02/03), product card, purchase request (part 06), task (part 07). Stock movements are never deleted | — |
| A5 | Download streams the bytes with the original name (`Content-Disposition: attachment`) and `X-Content-Type-Options: nosniff`; always as a download, never inline | 404 |
| A6 | Deleting removes the row, then the object; a failed object delete is logged, not shown to the user | — |
| A7 | If the storage is unreachable, uploads and downloads fail cleanly | 503 `File.StorageUnavailable` |
| L1 | The hub is `/hubs/live` (WebSocket, falling back to long polling). It uses the same JWT as the API (`access_token` query string for WebSockets) and refuses stale sessions the same way | 401 |
| L2 | After a save commits, the server sends `changed` to the interested clients: `{ topic, entity, id, action: "created" \| "updated" \| "deleted" }`. It is raised from the save itself (not from handlers), so every change is covered, including seeds and background work | — |
| L3 | A client joins groups when it connects, by what it may see: `user:<its id>` always; `projects` (projects.view), `production` (production.view), `inventory` (inventory.view), `procurement` (procurement.view), `tasks` (tasks.manage); `custom-fields` and `directory` (people, departments, roles) for any signed-in user. A change of permission applies when the client reconnects | — |
| L4 | Tasks and their chat also go to `user:<assignee>` and `user:<creator>`; an attachment goes to the topic of its owner (a task's to its two people) | — |
| L5 | The message carries ids only; the client refetches what it needs, so nothing leaks to someone who may not read it | — |
| L6 | Several API instances share the signals through the Redis backplane (Redis is already in the stack) | — |

## 5. Endpoints (`/api/v1`) and the hub
| Endpoint | Who | Notes |
|---|---|---|
| `POST /files` | the owner's edit permission | `multipart/form-data`: `file`, `ownerType`, `ownerId`, `subKey?`, `kind?`. 201 with the attachment |
| `GET /files?ownerType=&ownerId=&subKey=` | the owner's view permission | oldest first; `kind` filter optional |
| `GET /files/{id}` | the owner's view permission | metadata + ETag |
| `GET /files/{id}/content` | the owner's view permission | the bytes (A5) |
| `DELETE /files/{id}` | the owner's edit permission | If-Match |
| `/hubs/live` | signed in | SignalR; server to client only (`changed`). Not in OpenAPI, so it is described in the `.http` file's header and in §6 |

**Changed in earlier parts:** deleting components, projects, product cards, purchase requests and tasks also deletes their files (A4).

## 6. Hub contract
- Connect: `/hubs/live?access_token=<JWT>` (or the `Authorization: Bearer` header with long polling).
- Server → client, event name `changed`: `{ "topic": "inventory", "entity": "material", "id": "<guid>", "action": "updated" }`.
- Entities named as the custom fields part does where one exists: `bom-node`, `supplier`, `purchase`, `material`, `operation`, plus `project`, `program`,
  `warehouse`, `stock-movement`, `requisition`, `task`, `task-message`, `attachment`, `field-definition`, `employee`, `department`, `role`.
- There are no client → server methods.

## 7. Seed and deployment
- No demo files (the front end seeded none). A `storage` service (SeaweedFS, S3 on 8333, dev credentials) is added to `docker-compose.yml` and to `docker-compose.prod.yml`
  (credentials in `.env`, not published); `docs/DEPLOYMENT.md` gains the storage and WebSocket notes (the Caddy proxy already passes WebSockets).

## 8. Acceptance scenarios
1. Upload to each owner type with its edit permission; another permission → 403; a viewer lists and downloads but cannot upload or delete (§3).
2. Wrong extension for the kind, too large, empty or unsafe name, too many, unknown owner or invalid stage are refused with the listed errors (A1–A3).
3. Download returns the same bytes with the original name and the download headers (A5); delete removes the row and the object (A6).
4. Deleting a component, a product card, a purchase request or a task deletes its files (A4).
5. A client connected to the hub receives `changed` after a save of a record it may see, and nothing for one it may not; a task's chat reaches its two people (L2–L5).
6. Unauthenticated or stale-session connections are refused (L1); with storage down the API answers 503 (A7).
7. `dotnet test` green (the object store and the hub run against real containers/servers in the integration tests); endpoints under "Files" in `/docs`.

## 9. Decisions
**Need your opinion:**
- **Any S3-compatible store through `AWSSDK.S3`.** MinIO's community image is no longer published, so compose uses SeaweedFS; the code is unchanged if the store is swapped.
- **Limits:** 50 MB per file, 100 files per owner, extension-only checks (no antivirus, no content sniffing).
- **Files outside the owner's ETag**, so attaching never conflicts with someone editing the record.
- **Signals only** (ids, no data) with groups chosen at connect time; a permission change takes effect on reconnect.
- **Raised from `SaveChanges`** (one place) rather than from each handler, so no change can be forgotten.

**My calls:** `purchase` attachments are per stage (`sub_key`); the object key never contains the user's file name; task files follow the chat's access (assignee or `tasks.manage`);
`field-definition`, `employee`, `department` and `role` changes go to every signed-in user as ids only.

## 10. Out of scope
Thumbnails and previews, resumable or chunked uploads, antivirus scanning, file versions, share links, per-file permissions, an orphan-object sweeper job, typing indicators.
