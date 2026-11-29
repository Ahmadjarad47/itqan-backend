# Part 10: Component pictures — spec

> Phase 0 of the [pipeline](../MODULE-PIPELINE.md). Status: **delivered**. Written in English (as parts 06–09).
> Builds on part 03 (BOM nodes) and part 09 (files in object storage). Examples: `docs/http/10-pictures.http`.
> Tests: `tests/Erp101.Domain.UnitTests/Files`, `tests/Erp101.IntegrationTests/Files/PicturesTests.cs`.
> Part 03 §9 left "the component picture" for the files part; this closes it.

## 1. Goal
A component (BOM node) may carry **one picture**, shown on its card and detail page. The picture is a normal row in `files.attachments`
(kind `image`, owner type `bom-node`) whose bytes live in object storage, and the node points to it with `image_id`. Changing the picture
changes the node row, so it is protected by the node's ETag and reaches open screens through the existing `bom-node updated` signal.

## 2. Tables
| Table | Change |
|---|---|
| `bom.nodes` | `image_id uuid null`, foreign key to `files.attachments(id)` (`ON DELETE SET NULL`) |
| `files.attachments` | `kind` gains `image`; `CHECK (kind <> 'image' OR owner_type = 'bom-node')` |

- The DB text of the enum stays kebab-case (`image`). `AttachmentKind.Image` is added last, so the stored numbers of the other kinds are unchanged.
- Object key is the usual `bom-node/<node id>/<attachment id>`.

## 3. Permissions
| Operation | Permission |
|---|---|
| `PUT` / `DELETE nodes/{id}/image` | `bom.edit` |
| `GET nodes/{id}/image` | `projects.view` |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| I1 | Extension png, jpg, jpeg or webp; the content type must be `image/png`, `image/jpeg` or `image/webp` (the whole value, no parameters); the first bytes must also be a png, jpeg or webp, and the picture is served as what they are (400 `File.ContentMismatch`) | 400 `File.ExtensionNotAllowed` / `File.ContentTypeNotAllowed` |
| I2 | Size 1 byte to **2 MB** (also never above `Files:MaxBytes`); name rules as for any file | 413 `File.TooLarge` / 400 `File.Empty`, `File.InvalidName` |
| I3 | Images exist **only** on components. `POST /files` refuses `kind=image` (and any non-component owner), and `DELETE /files/{id}` refuses an image row: use the node endpoints | 400 `File.UseImageEndpoint` / `File.KindNotAllowed` |
| I4 | Replacing: the new object is stored first, then in one save the new row is added, `image_id` is switched and the old row is removed; the old object is deleted after the commit (rule A6). If the save fails the new object is removed | — |
| I5 | `DELETE nodes/{id}/image` clears `image_id`, removes the row and (after the commit) the object. A node with no picture answers 404 | 404 `BomNode.ImageNotFound` |
| I6 | Deleting a component or its project removes its picture row and object (rule A4, through `AttachmentCleanup`) | — |
| I7 | Pictures are **not files in the normal sense**: `GET /files` and the owner's attachment lists leave out kind `image` unless `kind=image` is asked for explicitly; they do not count toward the 100-files limit | — |
| I8 | `GET nodes/{id}/image` streams the bytes with the stored content type, `ETag` = the image id (quoted), `Cache-Control: private, max-age=86400`, `X-Content-Type-Options: nosniff`, shown inline (it is an `<img>` source). `If-None-Match` with the current id answers 304 with no body and no storage read. A new picture has a new id, so the cache refreshes by itself | 404 `BomNode.ImageNotFound` |
| I9 | Both write endpoints need `If-Match` with the node's version; the answer is the node (`BomNodeResponse`) with its new ETag | 428 / 400 / 412 |
| I10 | If the object store is down | 503 `File.StorageUnavailable` |

`BomNodeResponse`, the tree item (`ProjectTreeNode`) and `BomNodeChild` gain `imageId` (`Guid?`); the client builds the picture URL as
`/api/v1/nodes/{id}/image` and can use `imageId` to know whether to ask and to bust caches.

## 5. Endpoints (`/api/v1`)
| Endpoint | Who | Notes |
|---|---|---|
| `PUT nodes/{id}/image` | `bom.edit` | `multipart/form-data` with `file`; If-Match = node version; 200 `BomNodeResponse` + ETag |
| `DELETE nodes/{id}/image` | `bom.edit` | If-Match; 200 `BomNodeResponse` + ETag |
| `GET nodes/{id}/image` | `projects.view` | the bytes (I8); 304 on `If-None-Match` |

**Changed in earlier parts:** `GET /files` and `GET /files/{id}`-style lists hide images (I7); `POST /files` and `DELETE /files/{id}` refuse them (I3).

## 6. Live updates
The node row changes, so the existing interceptor already sends `changed { entity: "bom-node", action: "updated" }` to the `projects` group
(the attachment row also sends `attachment created/deleted`). Nothing new in the hub.

## 7. Acceptance scenarios
1. Upload a png to a node: 200, `imageId` set in the node, in the tree and in its parent's children; the ETag changed; `GET …/image` returns the same bytes and content type.
2. Replace it: a new `imageId`; the old object is gone from storage and the old row from the table; only one picture row remains.
3. Delete it: `imageId` is null; the object is gone; a second delete (or a GET) answers 404.
4. 3 MB image: 413. A `.gif`/`.pdf` name, or a `text/html` content type: 400. Empty: 400.
5. A user without `bom.edit` gets 403 on PUT/DELETE; without `projects.view`, 403 on GET.
6. `GET` with `If-None-Match` equal to the ETag: 304; with an old id: 200.
7. `GET /files?ownerType=bom-node&ownerId=…` does not list the picture; with `kind=image` it does; `POST /files` with `kind=image` and `DELETE /files/{pictureId}` are refused.
8. Deleting the node (or its project) removes the picture row and object.
9. Missing `If-Match` 428; stale 412.
10. `dotnet test` green; the three endpoints appear under "BOM" in `/docs`.

## 8. Decisions
**Need your opinion:**
- **The picture is an attachment row plus `bom.nodes.image_id`** (not a column holding bytes, not a second table): the storage, cleanup, audit and size rules of part 09 are reused as they are.
- **2 MB limit and three formats** (png, jpeg, webp); SVG and GIF are refused on purpose (SVG can carry scripts). Content is checked by its first bytes but not re-encoded; no thumbnails.
- **The picture is inside the node's ETag** (unlike other files), because `image_id` is a column of the node. Two people changing the picture or the node data at once get a 412 instead of overwriting each other.

**My calls:** one picture per node is kept by the handler (replacing removes every earlier picture row of the node in the same save) and by `image_id` being a single value (a unique index would clash with the replace, which adds the new row before removing the old one in one save); the picture is also reachable by id through `GET /files/{id}[/content]` for viewers (as a download), but never listed; the ETag of the picture is its id, so clients may cache it for a day without revalidating.

## 9. Out of scope
Several pictures per component, cropping, thumbnails or resizing, pictures for other owners (materials, projects).

## 10. Companion change: full lists in one call (`?view=full`)
Not about pictures, but delivered with this part: at application start the client no longer needs one call per row.

| List | With `view=full` each item is what this returns | Envelope (unchanged) |
|---|---|---|
| `GET roles` | `GET roles/{id}` (permissions, version) | plain array |
| `GET materials` | `GET materials/{id}` (locations, version) | `{ items, page, pageSize, total, hasNextPage }` |
| `GET warehouses` | `GET warehouses/{id}` (shelves, version) | plain array, depth first |
| `GET requisitions` | `GET requisitions/{id}` (lines, version) | `{ counts, page: { … } }` |
| `GET purchases` | `GET purchases/{id}` (stages, contacts, quotes, mcdm) | `{ items, page, pageSize, total, hasNextPage }` |
| `GET tasks` (tasks.manage) | `GET tasks/{id}` (progress entries, history) | `{ counts, page: { … } }` |
| `GET tasks/mine` (tasks.own) | `GET tasks/{id}` | plain array, own tasks only |

- `view` is `summary` (the default, byte-for-byte what the list returned before) or `full`; anything else is 400 `Request.InvalidView`.
- Filters, order, paging, counts and permissions are the list's own; `view=full` never widens what the caller may see.
- Each full list reads its related rows in a fixed number of statements (the names, codes and cards of every row in one query each), independent of the page size;
  the integration tests count the statements and compare every item with the single `GET`.
