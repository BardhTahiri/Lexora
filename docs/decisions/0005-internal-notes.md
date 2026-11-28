# Internal matter notes

This slice adds plain-text internal notes, visible to all administrators of the shared practice. Notes have no edit/delete endpoints: a correction is a new note. This preserves what was written without introducing revision tracking. It is not a tamper-proof audit system; a database owner can still change records.

The controller passes the authenticated identity claims to the Application service. Request JSON contains only the body. The service validates input, assigns the server UTC time and selects SuccessfulResponse/ErrorResponse. Domain classes remain plain classes with private setters. The author ID has a restrictive foreign key to the administrator; the author's display name is captured when the note is created so later renaming does not rewrite historical labels.

Infrastructure serializes inserts with archiving by locking the active parent matter inside a transaction. The runtime role receives only SELECT and INSERT on notes. An archived matter retains its notes, but its notes endpoints return 404, matching the current task endpoints. Lists are bounded to 25 per page, newest first with an ID tie-breaker. Concurrent inserts can shift offset pages.

React renders note bodies as text, preserving line breaks without interpreting HTML or Markdown. Failed saves retain the draft within the open dialog. Drafts are not persisted when the dialog is closed or the page reloads. Retrying a request whose response was lost can create a duplicate note; idempotency keys are outside this small slice. Query data is cleared on sign-out.

Existing installations must run the initializer to apply the migration and runtime grants. No public client link exposes these notes. PDF upload/preview remains the next M2 slice.

For Docker, run `docker compose up --build --wait app`. For native development, stop the API and run `dotnet run --project src/Lexora.Api -- --initialize` from the repository root with the same connection settings as the API, then restart it. Docker and native PostgreSQL databases are separate and need their own migrations.
