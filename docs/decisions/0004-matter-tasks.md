# Matter tasks

The first task slice supports adding, listing, completing and reopening tasks in matter details. A task has a required title, optional calendar due date and server UTC creation/completion timestamps. Past due dates are valid because outstanding work may already be overdue. There are no assignees or reminders in this slice.

Controllers delegate to MatterTaskService, which owns validation, pagination and response selection. The domain model protects titles and idempotent completion. Infrastructure stores tasks in PostgreSQL with a restrictive matter foreign key and a nonblank title constraint. No response service or generic repository is introduced.

Each write locks the active parent matter inside a transaction before touching its tasks. The same row is updated by archiving, so writes serialize with archive operations: a task write either finishes before archival or returns 404 after it. This also serializes completion changes on a matter; the last completed transaction wins. Repeated completion does not change the timestamp. This small lock scope is appropriate for the shared-practice demo; high-volume per-matter write traffic would warrant revisiting it.

Lists contain 25 tasks, newest first with an ID tie-breaker. New insertions can shift offset-based pages. Archive retains tasks but prevents reading or changing them through these endpoints. Authentication and CSRF use the existing global policy. Runtime DB access grants select/insert and completion-only updates; no delete permission is added.
