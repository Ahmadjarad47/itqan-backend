# Part 20: Backups from the admin screen — Spec

> Stage 0 of the [module pipeline](../MODULE-PIPELINE.md). Owner's request (2026-12-12): "in user management, the admin can create a database
> backup". Owner's choices: the backup is **kept on the server and listed**, it holds **the database and the uploaded files**, only the
> **system administrator** may use it, and a backup **can be restored from the page**.
>
> Status: **implemented, awaiting delivery approval.** Revised 2026-12-14 (owner: "copy the database and SeaweedFS every 12 hours"; "the server should not hold more than three copies, the NAS keeps the rest"): scheduled backups and server retention, B15 to B17.

## 1. Goal
An administrator presses **إنشاء نسخة احتياطية** on the users screen; the server writes one archive with the whole database and every uploaded
file, lists it with its date, size and author, lets the administrator download it, delete it, or restore the system to it. The nightly cron
backup on the host (`deploy/allinone/backup.sh`, database only) stays as it is and is independent of this part.

## 2. Data — no tables
Backups live **outside the database**, in a folder (`Backups:Directory`; all-in-one image: `/data/backups`, inside the one data volume,
owner `app`, mode 700). Keeping the list in the database would be wiped by the very restore it describes.

Each backup is two files with the same name:

| File | Content |
|---|---|
| `erp101-<yyyyMMdd-HHmmss>.tar` | `manifest.json` + `database.dump` (`pg_dump -Fc`) + `files/<object key>` for every object of the storage bucket |
| `erp101-<yyyyMMdd-HHmmss>.json` | the manifest beside the archive, so listing does not open archives |

Manifest: `{ id, name, kind (manual / before-restore / scheduled), status (running / ready / failed), createdAt, finishedAt, createdBy {id, name},
databaseBytes, fileCount, fileBytes, totalBytes, lastMigration, appVersion, error? }`. A `running` backup found at API start is marked `failed`
(the process stopped mid-way) and its partial archive removed.

## 3. Who
**Administrator role only** (`Role.IsAdministrator`), checked in every handler. It is not a catalog permission, so it cannot be granted to another
role (owner's choice). Anyone else: 403 `Backup.AdministratorOnly`.

## 4. Endpoints
| Method | Route | Body / query | Result |
|---|---|---|---|
| GET | `/api/v1/system/backups` | — | 200 `{ items: [manifest…] newest first, freeBytes, busy: {operation, backupId, startedAt} \| null }` |
| POST | `/api/v1/system/backups` | — | 202 the new manifest (`running`); the work runs in the background |
| GET | `/api/v1/system/backups/{id}` | — | 200 manifest (the screen polls it while `running`) |
| POST | `/api/v1/system/backups/{id}/download-link` | — | 200 `{ url, expiresAt }`: one-time link, valid 60 s |
| GET | `/api/v1/system/backups/download?token=` | — | 200 the `.tar` as an attachment, streamed (no sign-in header needed: the token is the proof) |
| DELETE | `/api/v1/system/backups/{id}` | — | 204 |
| POST | `/api/v1/system/backups/{id}/restore` | `{ confirmName }` (must equal the backup's name) | 202 `{ restoreBackupId: <safety backup id> }`; the work runs in the background |
| GET | `/api/v1/system/maintenance` | — (anonymous) | 200 `{ active, operation, startedAt, outcome? }` |

## 5. Rules
| # | Rule | Error |
|---|---|---|
| B1 | Only the administrator role uses any endpoint above (except the anonymous maintenance status and the token download). | 403 `Backup.AdministratorOnly` |
| B2 | One backup or restore at a time, across the whole system (Redis lock + in-process gate). | 409 `Backup.Busy` |
| B3 | A backup is written as `.part` and renamed only after `pg_restore --list` reads it back and every file was copied; otherwise `failed` with the reason, partial file removed. | — |
| B4 | Not enough free disk (estimate: database size + bucket size + 10 %) refuses before starting. | 507 `Backup.DiskFull` |
| B5 | Only a `ready` backup can be downloaded or restored; a `running` one cannot be deleted. | 409 `Backup.NotReady` / `Backup.Running` |
| B6 | Restore needs `confirmName` equal to the backup's name. | 400 `Backup.ConfirmationMismatch` |
| B7 | A backup whose `lastMigration` is unknown to this version of the code (made by a newer version) cannot be restored. | 409 `Backup.NewerVersion` |
| B8 | Before restoring, the system makes a `before-restore` backup of its current state (same as a manual one); if that fails, nothing is restored. | — |
| B9 | During a restore the system is in **maintenance**: every request except `GET /system/maintenance` and `/health` gets 503 `System.Maintenance` with `Retry-After`; SignalR clients are told and disconnected. | 503 |
| B10 | Database restore: other sessions of the database are ended, then the database is emptied and then loaded from the dump in one transaction (`pg_restore` piped into `psql --single-transaction`, see section 11); any error rolls the database back untouched. Then pending migrations are applied (an older backup is brought up to this version). | — |
| B11 | Files: every object in the archive is written back, then objects not in the archive are deleted. A failure here leaves the database restored and reports `failed`, pointing at the `before-restore` backup. | — |
| B12 | After a restore: the whole cache is flushed, every refresh token is revoked and every security stamp changes — **everyone, the administrator included, signs in again**. | — |
| B13 | Download links are single use and expire after 60 s. | 404 `Backup.LinkInvalid` |
| B14 | Backup created / downloaded / deleted / restored are written to the audit log; the restore entry is written **after** the restore, so it survives it. | — |
| B15 | The list shows the free disk space. How many backups stay on the server is B17. | — |
| B16 | Every `Backups:ScheduleHours` hours (default **12**; 0 turns it off) the system makes a **scheduled** backup, the same archive as a manual one (database + every file of the bucket), by «النظام». The scheduler looks every `Backups:ScheduleCheckMinutes` (5), first one interval after start; it is due when none is running, the last scheduled backup that finished well is at least the interval old, and the last attempt at least an hour old. The start of the last good one is remembered in `schedule.json` beside the backups, so deleting a scheduled backup does not bring the next one forward. Busy (B2) or not enough disk (B4): it waits for the next look. The NAS pulls it like any ready backup. | — |
| B17 | The server keeps only the newest `Backups:KeepOnServer` (default **3**; 0 keeps all) **ready** backups of any kind (manual, scheduled, before-restore); older ones are deleted automatically at the scheduler's next look (every 5 minutes). Failed ones (no archive) do not take a place and are deleted after a day. A running backup, and one a backup or restore is using, are never deleted. The NAS pulls each backup within 15 minutes and keeps its own copies. Each deletion is audited (B14) as by «النظام». | — |

## 6. Front end (`/admin/users`)
A card **النسخ الاحتياطي** under the users table, shown only when the signed-in role is the administrator:
- **إنشاء نسخة احتياطية** button; table: date, kind (يدوية / قبل الاستعادة / تلقائية), created by, database size, files (count + size), total, status chip
  (جارٍ / جاهزة / فشلت + reason); free disk space above the table; while one is running, the row shows a spinner and the list refreshes every 3 s.
- Per row: **تنزيل** (asks for a link, then lets the browser save it directly), **استعادة**, **حذف** (confirmation dialog).
- Restore dialog: red warning (all data and files since that backup are lost; a safety backup is made first; everyone signs in again), the
  administrator types the backup's name to enable the button.
- App-wide: when any request gets 503 `System.Maintenance`, a full-screen overlay **النظام قيد الاستعادة…** polls `/system/maintenance`; when it
  ends, it shows the outcome and returns to the sign-in page.

## 7. Infrastructure
- `pg_dump` / `pg_restore` run by the API as processes, connecting with the API's own connection string (password via `PGPASSWORD`, never on the
  command line). All-in-one image: PostgreSQL 16 tools are already there. `Dockerfile` (split compose, PostgreSQL 17): add `postgresql-client-17`
  from the PostgreSQL apt repository. Local development: `Backups:ToolsDirectory` points at the folder with the tools.
- `/data/backups` created by `entrypoint.sh` (owner `app`, 700). Split compose: a `backups` volume mounted on the API.
- Object store: `IFileStorage` gains `ListKeysAsync` (paged S3 listing).
- Archive written with `System.Formats.Tar` as a stream (no temporary copy of the files).

## 8. Acceptance scenarios (integration tests, real PostgreSQL + object store)
| # | Scenario |
|---|---|
| S1 | Administrator POST → 202 `running`, then `ready`; the archive holds manifest, a dump `pg_restore --list` accepts, and every uploaded file. |
| S2 | A user with every catalog permission but not the administrator role → 403 on every endpoint. |
| S3 | Second POST while one is running → 409 `Backup.Busy`. |
| S4 | Download link works once, then 404; an expired link 404. |
| S5 | Delete a ready backup → 204, both files gone; delete a running one → 409. |
| S6 | Restore: create data A, back up, create data B, upload a file, restore → A present, B and the new file gone; a `before-restore` backup exists and contains B. |
| S7 | During restore, other requests get 503 `System.Maintenance`; after it, old access/refresh tokens are refused (401). |
| S8 | Restore with a wrong `confirmName` → 400; a backup with an unknown last migration → 409 `Backup.NewerVersion`. |
| S9 | A restore whose dump is broken → database unchanged, status `failed`, maintenance ends. |
| S10 | Audit log after restore contains the restore entry. |
| S11 | A due schedule makes one ready `scheduled` backup by «النظام» with the dump and every file; not again within the interval; keeping 1 deletes the older manual backup (audited); after the administrator deletes the scheduled one, no new one is made before the interval. |

Front end: card hidden for a non-administrator; create → polling → ready; restore dialog button disabled until the name matches; maintenance overlay.

## 9. Decisions
**By the owner:** stored on the server and listed; database + files; administrator role only; restore from the page.

**Taken by me (correct me):**
- D1 Backups are files in the data volume, not database rows (B2 of section 2's reason).
- D2 A safety `before-restore` backup is always made first (B8), so a wrong restore can be undone by restoring that one.
- D3 Everyone signs in again after a restore (B12).
- D4 Download by one-time link so large archives go straight to disk, not through the browser's memory.
- D5 (revised by the owner 2026-12-14) The server keeps the newest three backups (B17); older copies live on the NAS.
- D6 The backups folder is inside the same volume as the data: it protects against mistakes and bad updates, **not** against losing the disk —
  the administrator should download important backups to another machine.

## 10. Out of scope
- Uploading a backup file from a computer to restore it (e.g. moving to a new server) — later part if wanted.
- Restoring only part of the data (one project, only files).
- Encrypting the archive.

## 11. Implementation notes
Where the code settled a detail the spec left open, or differs from it:
- **Download link.** `url` is a path on the server (`/api/v1/system/backups/download?token=…`), not an absolute address; the front end prefixes its own origin.
- **Maintenance outcome.** `outcome` is `{ status (succeeded | failed), finishedAt, backupId, backupName, safetyBackupId, message }`, kept in Redis for a day. A restore that fails
  before the database is touched (the safety backup failed, the archive or its dump is damaged) never enters maintenance: S9's "broken dump" is found while the system is still
  up, by reading the dump back with `pg_restore --list`; a failure inside `pg_restore` itself is also handled (the transaction rolls back, maintenance ends, `failed`).
- **`manifest.json` is the last entry of the archive** (after `database.dump` and the files), so that it describes what was really written even if a file was deleted while the
  backup ran. The `.json` beside the archive is the authority for listing.
- **Cache flush (B12)** deletes every key under `erp101:` and `idem:` except `erp101:backup:*` (the lock, the maintenance flag and its outcome, the download links).
- **One API instance** is assumed at start: the recovery that marks `running` manifests `failed` also clears the Redis lock and maintenance flag.
- **PostgreSQL 18 tools** dump statistics a 17 server cannot load; the API passes `--no-statistics` when the tools are version 18 or newer.
- **B10 empties the database first, in the same transaction** (instead of `pg_restore --clean --if-exists`, which only drops what the dump contains): `pg_restore --no-owner --no-privileges -f -`
  writes the dump as SQL and it is piped into `psql -X -q -v ON_ERROR_STOP=1 --single-transaction -f <preamble> -f -`. The preamble drops every schema except `public` and the system ones
  (CASCADE), then every table, view, sequence, collation, routine and type left in `public` (the EF migration history included), so nothing a newer version added survives; extensions are left alone.
  If anything cannot be dropped or loaded the transaction rolls back and the database is untouched. `Migrate()` then runs, so an older backup is brought up to this version. Both processes
  are killed on cancel or timeout; a non-zero exit of either is a failure with the end of its stderr in the message. `psql` must sit beside `pg_dump` (it does in the client packages).
- **Object content types** are not kept in the archive; restored objects are written as `application/octet-stream` (downloads take the type from the file name, not the object).
- **Erp101.Domain.Common.ErrorType.InsufficientStorage** (507) was added for `Backup.DiskFull`.
