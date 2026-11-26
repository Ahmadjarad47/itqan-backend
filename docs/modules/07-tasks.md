# Part 07: Tasks and chat — spec

> Phase 0 of the [pipeline](../MODULE-PIPELINE.md). Status: **delivered** (spec approved 2026-11-26, decisions in §8 as approved).
> Tests: `tests/Erp101.Domain.UnitTests/Tasks/WorkTaskTests.cs` and `tests/Erp101.IntegrationTests/Tasks/TasksTests.cs`. Examples: `docs/http/07-tasks.http`.
> Written in English (as part 06).
> Reference: `frontend/src/app/domain/models/task.ts`, `domain/rules/task-flow.ts`, `application/state/task.store.ts`,
> `application/use-cases/task-workflow.use-case.ts`, `application/queries/{task-view,notifications}.query.ts`, `features/tasks/*`,
> `infrastructure/seed/tasks.seed.ts`.

## 1. Goal
- **Tasks** (TSK-YYYY-NNN), three kinds:
  - **operation**: executes a routing operation of a component (part 04);
  - **purchase**: works a stage of the component's purchase request (part 06);
  - **custom**: free work with a title, for a component or not linked to any project.
- Sent by a manager to one employee of a department, with start/end dates, notes and a target quantity.
- The employee **accepts or returns** it (reason: time / wrong department / other + note), **starts** it, **logs progress**
  (quantity, quality ok, note) and **completes** it. A returned task is **re-sent** by the manager (maybe to someone else).
- **Chat** between the manager and the assignee inside the task, with unread counts per person.
- Archive / restore for the manager's list.

## 2. Tables (schema `tasks`)
| Table | Columns | Constraints |
|---|---|---|
| `tasks` | `id`, `number`, `kind`, `project_id`, `node_id`, `operation_id`, `purchase_id`, `purchase_stage`, `title`, `description`, `created_by_id`, `department_id`, `assignee_id`, `start_date`, `end_date`, `notes`, `status`, `archived`, `seen_by_assignee`, `reject_reason`, `reject_note`, `target_quantity`, `revision` + stamps + `xmin` | `number` unique; `end_date ≥ start_date`; `target_quantity > 0`; kind matches its links |
| `task_progress` | `id`, `task_id`, `at`, `completed_quantity`, `quality_ok`, `note` | quantity ≥ 0 |
| `task_events` | `id`, `task_id`, `status`, `at`, `note`, `by_id` | history of status changes |
| `task_messages` | `id`, `task_id`, `author_id`, `at`, `text` | text 1–2000 |
| `task_chat_reads` | `task_id`, `employee_id`, `read_at` | PK (task, employee) |

- A task is one aggregate for its status, progress and history (bump `revision` → ETag).
- **Chat is outside the ETag**: messages and read markers don't bump the task's version, so two people chatting never get 412.

### Lists
| List | Values |
|---|---|
| Kind | `operation`, `purchase`, `custom` |
| Status | `sent`, `accepted`, `rejected`, `active`, `completed` |
| Reject reason | `time`, `department`, `other` |

## 3. Permissions
| Operation | Who |
|---|---|
| All tasks list, create, re-send, archive, delete | `tasks.manage` |
| My tasks list; accept / return / start / progress / complete / mark seen | `tasks.own` **and** being the task's assignee (else 403 `Task.NotAssignee`) |
| Read one task, chat (read, post, mark read) | the assignee, or anyone with `tasks.manage` |

## 4. Rules
| # | Rule | Error |
|---|---|---|
| T1 | Number `TSK-<year>-NNN`, one after the year's highest | — |
| T2 | Status moves: sent → accepted \| rejected; accepted → active; active → completed; rejected → sent (only by re-send) | 422 `Task.InvalidStatus` |
| T3 | Create: assignee belongs to the department; end ≥ start; **operation** = an uncompleted operation of the component (target defaults to the lot size); **purchase** = a stage not yet done of the component's request (target 1); **custom** needs a title (project/component optional) | 400 / 422 |
| T4 | Return needs a reason; the note is required for `other` | 400 |
| T5 | Re-send (rejected only): new department/assignee (assignee in it), clears reason, `seen_by_assignee = false`, history "re-sent" | 422 |
| T6 | Progress only while active; quantity ≥ 0. An **operation** task raises the operation's progress to the task's % (never lowers it) | 422 |
| T7 | **Completing an operation task completes its operation in the same save** (part 04 R7, with the consumables taken from stock; short stock refuses both, part 05b P4) | 422 from part 05b |
| T8 | Every status change adds a history row (status, time, by whom, note) | — |
| T9 | Chat: text 1–2000; the author's own read marker moves to the message time. Unread = others' messages after my marker | 400 |
| T10 | Delete (manager): only while `sent` and not seen by the assignee | 409 `Task.Started` |
| T11 | Deleting a component or project (parts 02/03) deletes its tasks with their progress, history and chat; deleting an operation (part 04) or a purchase request (part 06, also when a "make" decision drops it) deletes its tasks. A department that tasks were sent to is not deleted | 409 `Department.HasTasks` |

**Computed:** display title (`<sequence> — <operation name>`, `شراء — <stage label>`, or the custom title), context
(component · project code, or standalone), completed quantity, progress % (100 when completed), overdue (not completed and end < today),
unread count for the caller.

## 5. Endpoints (`/api/v1`)
| Endpoint | Who | Notes |
|---|---|---|
| `GET /tasks` | `tasks.manage` | paged; `status`, `archived`, `kind`, `assigneeId`, `departmentId`, `projectId`, `nodeId`, `overdue`; counts per status |
| `GET /tasks/mine` | `tasks.own` | the caller's non-archived tasks, with unread counts |
| `GET /tasks/{id}` | assignee or `tasks.manage` | + progress, history, ETag |
| `POST /tasks` | `tasks.manage` | T1, T3 |
| `DELETE /tasks/{id}` | `tasks.manage` | If-Match, T10 |
| `POST /tasks/{id}/resend` | `tasks.manage` | `{ departmentId, assigneeId, note }`. If-Match, T5 |
| `PUT /tasks/{id}/archived` | `tasks.manage` | `{ archived }`. If-Match |
| `POST /tasks/{id}/seen` | assignee | no If-Match (idempotent) |
| `POST /tasks/{id}/accept` · `/start` · `/complete` | assignee | If-Match, T2, T7 |
| `POST /tasks/{id}/return` | assignee | `{ reason, note }`. If-Match, T4 |
| `POST /tasks/{id}/progress` | assignee | `{ completedQuantity, qualityOk, note }`. If-Match, T6 |
| `GET /tasks/{id}/messages` | assignee or `tasks.manage` | oldest first |
| `POST /tasks/{id}/messages` | assignee or `tasks.manage` | `{ text }`, no If-Match, T9 |
| `POST /tasks/{id}/messages/read` | assignee or `tasks.manage` | marks all read for the caller |

**Changed in earlier parts:** component / project / operation deletes remove their tasks (T11).

## 6. Seed (`Seed:Demo`)
The 12 tasks of `tasks.seed.ts` (10 operation tasks at their statuses with progress and one chat, one purchase task on ATL-3.3's
RFQ stage with a chat, one standalone custom task), mapped to the demo employees (e-1…e-9, u-pm as manager, u-buyer) and the
demo operations by component code + sequence. Seeded completions don't complete operations again (production demo stays as is).

## 7. Acceptance scenarios
1. `tasks.own` alone can't list all or create; `tasks.manage` alone can't accept someone else's task; another employee gets 403.
2. Create each kind; wrong department/assignee, completed operation, done purchase stage, missing title → errors (T3).
3. Status path sent → accepted → active → completed; illegal jumps → 422 (T2); return with reason, re-send to another person (T4, T5).
4. Progress on an operation task raises the operation's progress and never lowers it (T6).
5. Completing an operation task completes the operation and posts its consumables; short stock → 422 and nothing changes (T7).
6. Chat: both sides post; unread counts per person; mark read; posting needs no If-Match and doesn't change the ETag (T9).
7. Delete only while sent and unseen (T10); deleting the component removes its tasks (T11).
8. Stale ETag → 412; changes audited; `dotnet test` green; endpoints under "Tasks" in `/docs`.

## 8. Decisions
**Approved as written:**
- Chat outside the ETag (messages and read markers don't change the task's version).
- Quality "not ok" in progress is recorded on the task only; it does not reject the operation's QC (the backend's QC rejection needs
  a rework target, chosen on the routing screen). The front end set the operation to rejected.
- Completing an operation task completes the operation in the same save, refused when consumables are short.

**My calls:** numbers `TSK-<year>-NNN` (front end: TSK-101…); history keeps who made each change; a manager can't act as the assignee;
completed tasks are final (no reopen); no edit of a sent task (re-send covers a wrong assignee).
Added while building:
- Endpoints that both the assignee and managers use (`GET /tasks/{id}`, the chat) take the policy `tasks.own|tasks.manage` (any of them) and then check in the handler that the caller is the assignee or holds `tasks.manage` (403 `Task.NotAssignee`).
- Task creation derives the project and component from the operation (kind operation) or the component (kind purchase); the client's `projectId` is only used by custom tasks.
- The assignee must be an **active** employee of the department.
- Chat posts and read markers are written on their own (the marker moves forward only), so an unread count never goes up for what you wrote yourself.
- A component's purchase tasks are not created unless it already has a request (422 `Task.PurchaseNotFound`).

## 9. Out of scope
Task attachments (part 09), live push of new messages (part 09 SignalR), a cross-module notifications feed (later dashboard part),
editing a sent task.
