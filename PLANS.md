# Milestones (update after each task)
- [x] M1 Nov 27: scaffold, Docker, DB/migrations, auth, seed, UI shell, CI. Clean-clone startup and login verified locally.
- [x] M2 Nov 28: clients/matters/tasks/notes, search/filter, PDF upload and preview. Persisted CRUD verified across delivered slices.
- [ ] M3 Nov 29: immutable versions, signature requests, token policy, outbox, PDF generation. Test concurrency and failures.
- [ ] M4 Nov 30: public sign portal, admin signing, state progress, email delivery, signed PDF download. E2E.
- [x] M5 Dec 2: external upload, review/correction loop, notifications/activity, pending actions. E2E.
- [ ] M6 Dec 2: polish, accessibility/mobile, security regression, deployment preparation, README/ADRs/demo data.
- [ ] M7 Dec 3: fresh clone smoke test, verify hosted demo if available, review all requirements, submit before deadline.
## Current status

Sign-in shows a circular progress indicator during authentication, announces the wait to screen readers and prevents repeat submissions. Reduced motion keeps the indicator still and preserves the status text.

Sendcorex HTTPS transport uses the existing mail queues and a server-side API key. It disables open and click tracking and uses Sendcorex idempotency keys for retries. SMTP remains available for Mailpit. See the Render settings in the README.

Client PDF uploads (Dec 1): the matter Requests tab issues and revokes seven-day upload links. Clients can submit one PDF without an account. The Admin can review the received file and use the existing signing workflow. Apply the ClientUploadRequests migration using the initializer from an updated build. See ADR 0018.

Verification: the Release build had zero warnings, all 42 .NET tests passed with isolated PostgreSQL 17, and EF reported no model drift. Frontend lint, type checking, production build and four Vitest tests passed. The client upload, Admin signing, and workspace accessibility Playwright checks passed. The upload replay assertion passed after changing it to reopen the link in a fresh tab. The public upload page was inspected at 375, 768 and 1440 px. The full browser suite and live deployment were outside this run.

Submission review and corrections (Dec 1): Admins accept submitted PDFs or create a linked correction with instructions. The replacement uses a new seven-day link and preserves the original PDF. Apply the UploadRequestReview migration. See ADR 0019.

Verification: all 42 .NET tests passed against isolated PostgreSQL, including concurrent review, correction upload and acceptance. The Release build, EF model check, frontend lint, type checking, production build and four unit tests passed. Playwright verified the correction loop and Admin signing. The review form was visually checked at 375, 768 and 1440 px. The full browser suite was outside this run.

Upload request email and follow-ups (Dec 1): optional recipient email on initial and correction requests, SMTP status in Requests, and one follow-up after three days while the upload is outstanding. Apply the UploadRequestEmail migration before enabling the worker. See ADR 0020.

Verification: Release and frontend production builds passed, EF reported no model drift, and 43 .NET and four frontend unit tests passed. Playwright verified manual upload, signature email, and upload and correction emails through local Mailpit. The new upload mail test passed after separating field help from its accessible label. Live SMTP and the full browser suite were outside this run.

Admin notifications and client activity: completed client uploads and signatures appear in the Admin bell inbox and the matter Activity tab. Apply the AdminNotifications migration through the initializer. See ADR 0021.

Verification: all 47 .NET tests passed on isolated PostgreSQL. Release build, frontend lint and production build, and the EF model check passed. Targeted Playwright checks validated marking a notification read, navigating to the matter workflow, keeping the upload awaiting review, and preserving the Activity entry. The workspace accessibility check passed. The inbox was visually checked at 375, 768 and 1440 px.

Pending actions (Dec 2): the practice overview shows review, task, upload and signature work for active matters, with full counts and five previews per group. Routes open the relevant matter tab. The dashboard derives results from the existing records and needs no migration. See ADR 0022.

Verification: all 47 .NET tests passed against isolated PostgreSQL. Release build, frontend lint, type checking, production build, four Vitest tests and the EF model check passed. Two targeted Playwright tests verified the upload-to-review workflow and responsive workspace accessibility. The populated panel was visually checked at 375, 768 and 1440 px. Full browser regression and live smoke testing remain release checks.

Matter activity coverage (Dec 2): Activity now includes document changes, request reviews, task changes and signing events. Apply the MatterActivityHistory migration. It preserves previously recorded client activity. See ADR 0023.

Verification: 47 .NET tests passed against isolated PostgreSQL. Clean initialization and upgrade with an existing notification passed, and EF reported no model drift. Frontend lint, type checking, production build and four Vitest tests passed. Three targeted Playwright checks passed, covering the correction timeline, Admin signing and workspace accessibility. The populated timeline was inspected at 375, 768 and 1440 px.

Final release checks remain.

Admin signing (Nov 30): authenticated Admins can sign an exact PDF version with explicit consent and a typed account name. The form lives in the version's Signature requests panel and shows the stored signer, signing date and signed PDF download after signing. PostgreSQL stores the Admin ID, signed PDF, hashes and UTC timestamp without changing the original. An active client invitation or any previous signature blocks the action. The API also checks that the document belongs to the active matter. API contracts and ADR 0017 document the routes and schema. Apply the AdminSigning migration through the initializer before use.

Verification: Release build passed with zero warnings, all 41 .NET tests passed against an isolated PostgreSQL 17 cluster, and EF reported no pending model changes. The new integration test covers authentication, CSRF, consent/name validation, active invitation conflict, concurrent signing, hashes, PDF page count, original-byte retention and archived access. The migration succeeded both on a fresh test schema and while upgrading a schema at the previous ClientSigning migration. Docker did not respond, so the container build and hosted CI were not run for this slice.

Frontend verification: lint, type checking, production build and all four Vitest tests passed. Two targeted Playwright tests passed against the migrated API and isolated PostgreSQL. The signing test checked consent, name validation, persisted status after reload, downloading the signed PDF and preservation of the original bytes. Reviewed the form at 375, 768 and 1440 px. The workspace visual and accessibility regression also passed.

Brand update (Nov 30): the supplied emerald eagle-and-scales wordmark is used directly through the shared Brand component and as the favicon, without a background tile or duplicate text. No application behavior or API changed. Frontend lint, type checking and production build passed. The landing navigation was visually checked at 1440 and 390 px; other authenticated surfaces were not reopened for this asset-only change.

Authenticated workspace redesign (Nov 30). The shell, practice overview, client directory and register now use a compact emerald design system. A full-page matter workspace replaces the details modal and exposes Overview, Documents, Signatures, Tasks and Notes. Clients and matters use focused dialogs and PDF versions use a drawer. The landing page, existing write contracts, signing rules and database schema are preserved. Added an Admin-only active matter read and optional priority/sort parameters for register pagination. See [UI redesign](docs/UI-REDESIGN.md), [screenshots](docs/ui-review/README.md) and ADR 0016.

Verification: TypeScript and production build passed. The .NET Release build reported zero warnings and all 40 tests passed with isolated PostgreSQL 17. All 26 Playwright tests passed against the rebuilt app, including Mailpit signing, client and matter writes, archive confirmation, file drop, version actions and the four-width review. Reviewed desktop and mobile captures and corrected cramped names, stacked row actions and wrapping tabs before capturing again. Axe and authenticated console checks passed at 1440, 1280, 768 and 390 px. The baseline ran in local Compose. The new isolated Compose startup stalled, so final checks used a native .NET host and temporary PostgreSQL with the local Mailpit service. These checks do not include hosted CI.

The dedicated activity log remains part of the existing milestones. Overview displays recent notes and outstanding tasks from the existing first pages. No upload percentage or client matter counts are available from current APIs.

Frontend redesign (Nov 30): public landing at `/`, workspace at `/workspace`, existing workspace hash bookmarks retained, and `/sign` unchanged. A shared dark green/mint presentation layer restyles sign-in, dashboard, client and matter forms, document/signature controls and the public signing screen. Landing includes responsive navigation, interactive capability previews and the supplied liquid-type moment. No API client or backend behavior changed. See ADR 0015 and `docs/frontend-design-plan.md`.

Verification: final frontend lint, TypeScript/production build and all four unit tests passed. The isolated Docker Release build reported zero warnings/errors. All 25 Playwright tests passed against the rebuilt Docker app, including all 20 existing workflow tests and five landing viewport checks (320, 390, 768, 1024, 1440), axe checks, menu navigation, anchor reloads and horizontal overflow. The first landing run found decorative overflow; this was fixed before the successful full rerun. Skill visual checks are recorded in the frontend design report. No commit, push or deployment.

Local email troubleshooting: Compose now publishes Mailpit SMTP on loopback port 1025 for a native API. README documents the separate environment settings needed by `dotnet run`; root `.env` applies only to Compose. This addresses Prepared invitations created in a local PostgreSQL database while a separate Docker app/database is running. Verify the user's local request reaches Mailpit after the native API restarts.
Client signing is implemented. The public form requires a reviewed PDF download, explicit start, matching signer name, typed signature and consent. PostgreSQL retains a signed PDF with a certificate page, original and output hashes, UTC time and a one-signer-per-version constraint. Admins see Started and Signed and can download the signed result. See ADR 0014. Gmail API delivery remains deferred at the user's request. Apply the ClientSigning migration through the initializer.

Verification: the isolated Compose Release build passed with zero warnings, all 40 backend/PostgreSQL tests passed, and EF reported no pending model changes. Frontend lint/build and four unit tests passed. The Mailpit browser test completed invitation, anonymous PDF review, consent, signing and reopening the completed link. The full 20-test browser run passed 19 tests; the signing test failed on an ambiguous test label selector, which was corrected and then passed in a targeted rerun. The full suite was not repeated after that test-only fix. The original PDF bytes, signed PDF page count, stored hashes, concurrent completion and unauthorized signed download are asserted in the PostgreSQL test. Hosted CI was not run.

Intentional signature viewing is implemented. Inspection remains read-only; the first successful public PDF download stores a UTC Viewed timestamp, and the Admin request list shows Viewed. Concurrent downloads use database locks and keep the first timestamp. The migration and runtime grant must be applied through the initializer. See [ADR 0013](docs/decisions/0013-intentional-signature-view.md). Next slice: signer consent and a preserved signed PDF. Gmail API delivery remains deferred at the user's request.

Verification: isolated Compose Release build passed without warnings and all 40 PostgreSQL/backend tests passed after correcting a test assumption about older requests. Frontend lint and build passed. The full browser suite and hosted CI were not rerun for this slice.

Signature invitation delivery is implemented. An optional worker sends the encrypted outbox link by SMTP, records acceptance, retries transient failures twice, and removes the encrypted payload after processing. The Admin request list shows Prepared, Sent or Delivery failed alongside the existing expiry and revocation states. Apply the new migration through the initializer. See [ADR 0012](docs/decisions/0012-signature-email-delivery.md) and the README Mailpit setup. Next slice: client consent and signing with an immutable signed PDF.

Verification: `docker compose --profile checks run --build --rm tests` passed all 40 tests in an isolated Compose project, including retry timing, terminal failures, concurrent workers, and skipped expired or revoked mail. Release build reported zero warnings or errors. Fresh Compose initialization, EF model drift, frontend lint/build and all 4 frontend unit tests passed. The full `npm run test:e2e` suite passed all 20 tests with the local email worker enabled, including email arrival in Mailpit, persisted Sent status and exact PDF download through the emailed link. Hosted SMTP, hosted CI and upgrade with preexisting outbox data were outside this verification run.

Public signature PDF review is implemented. A client can deliberately download the exact version named on the invitation page. The download rechecks the token and matter on every attempt and leaves signature state unchanged. No dependencies or migration added. See [ADR 0011](docs/decisions/0011-public-signature-pdf-review.md). Next slice: invitation delivery, followed by consent and signing.

Verification: the isolated Compose Release build succeeded with zero warnings or errors and all 40 backend tests passed, including original bytes after newer versions are uploaded and blocked downloads for invalid, revoked, expired or archived invitations. EF model drift check, frontend lint/build and all 4 frontend unit tests passed. Three targeted Playwright tests passed against the Compose app, including mobile download retry with mocked responses, real invalid-link handling, and workspace navigation after reload. Hosted CI and the full browser suite were outside this verification run.

Latest slice on `feature/public-signature-inspection`: anonymous token inspection for one exact PDF version, a public `/sign#TOKEN` review page, uniform 404 for invalid/expired/revoked links, IP rate limiting and fragment removal before the API call. The page shows metadata only. Next: email delivery and PDF review/signing actions. See ADR 0010. No migration or dependencies in this slice.

Verification: Docker Release build had zero warnings/errors; all 40 backend tests passed against PostgreSQL, including valid, malformed, revoked and expired tokens. Frontend lint/build and 4 unit tests passed. One targeted Playwright test passed against an isolated fresh Compose stack with axe accessibility checks. `git diff --check` passed. A native Vitest run initially hit a Windows sandbox worker-spawn error; the approved rerun passed. Full browser regression and hosted CI were not rerun. No commit, push, merge or deployment.

Latest slice on `feature/signature-link-outbox`: secure token generation and encrypted delivery staging. New requests store a 256-bit token hash; the encrypted raw token enters a one-row outbox atomically. Older prepared requests remain readable with null token hashes and require a later reissue path. No email is sent or public link exposed. Next: delivery worker and public token verification. See ADR 0009. Apply the migration with the initializer against the database used by your API.

Verification: Docker Release build passed with zero warnings/errors; all 40 backend tests passed, including encrypted-token round trip, hash equality, duplicate request handling and transactional persistence. EF model-drift and `git diff --check` passed. No frontend changes or browser tests in this slice. Hosted CI and upgrade of an existing request database were not rerun. No commit, push, merge or deployment.

Signature-request delivery checks: all 3 targeted document/request browser tests passed at 375/768/1440px, including prepare, revoke and persisted status after reload. Axe checks passed and screenshots were inspected at all three widths. Fresh initialization and migration of the previous isolated version-history database succeeded. EF model-drift and diff checks passed. The full browser regression suite was not rerun. Temporary stacks were stopped with volumes retained. Nothing committed, pushed, merged or deployed.

To run this slice: `docker compose up --build --wait app`, or stop the native API and run `dotnet run --project src/Lexora.Api -- --initialize` with its local database settings before restarting. The initializer applies the SignatureRequests migration and runtime permissions.

Latest slice: Admin signature-request preparation on `feature/signature-requests`. Choose a signer for an exact PDF version, retain requests, show seven-day expiry and revoke idempotently. UI explicitly says Prepared and that no email has been sent. Concurrent duplicate requests are rejected. Next slice: secure token issuance and encrypted email outbox/delivery, followed by the client signing portal. Secure-link and signing requirements remain incomplete until those slices are delivered. See ADR 0008.

Verification so far: all 40 backend tests passed with expanded coverage for concurrent request creation, CSRF, recipient validation, expiry, revocation, wrong-parent/archived access and version binding. Release build had zero warnings/errors. Frontend lint/build and 4 unit tests passed; EF model-drift check passed. Browser and upgrade results follow below. No new dependencies. Apply the migration and runtime grants using the initializer for the database your API actually uses.

Version-history delivery verification: all 3 targeted browser tests passed at 375/768/1440px, including new version upload, reload and exact-byte original download. Axe checks passed; screenshots inspected at each size. Fresh initialization and upgrade of the isolated previous rename database passed; all three pre-existing PDFs retained exact bytes, hashes and names and became version 1. EF model-drift check and `git diff --check` passed. Full browser suite was not rerun. Temporary test stacks stopped; volumes retained. Nothing committed, pushed or deployed.

Apply the new migration before starting the updated API: Compose `docker compose up --build --wait app`; native development, stop the API and run `dotnet run --project src/Lexora.Api -- --initialize` using the same local database settings, then restart. Docker and native PostgreSQL are separate databases.

Latest slice: document version history on `feature/document-versions`. Existing PDFs migrate to version 1; new uploads preserve prior bytes/hashes and receive sequential numbers. Latest-only search/listing, paginated history and private downloads are implemented. Architecture and limitations are documented in ADR 0007. Next: secure signature requests bound to exact version IDs. Historical delivery notes follow.

Version verification: Docker Release build passed with zero warnings/errors; all 40 backend tests passed, including simultaneous version uploads, original-byte/hash preservation, CSRF, wrong-parent and archived access. Frontend lint/build and 4 unit tests passed. No new dependencies. Browser and migration-upgrade results follow below. Remaining limitations include duplicate versions on retried uploads, no signing yet and no parser isolation/malware scanner.

Rename verification: Docker Release build passed with zero warnings/errors; all 40 backend tests and 4 frontend tests passed. Lint/build and diff checks passed. All 3 targeted PDF browser tests passed at 375/768/1440px, including rename/reload persistence and axe accessibility checks. Full browser regression suite was not rerun. Temporary test containers removed, volumes retained. No commit/push/merge performed.

Document rename is implemented on `feature/document-rename`: editable filenames, validation, persistence and original-byte preservation. No schema migration; Compose installations must rerun the initializer to grant UPDATE on the Name column. Remaining feature areas: immutable version history; secure signature requests; email/outbox delivery; client signing; Admin signing; external uploads; review/corrections; notifications/activity/pending actions. Final polish, security and submission verification follow. Verification results for this slice are recorded below.

Latest slice: filename search within a matter on `feature/document-search`. Search is validated in Application and executed in PostgreSQL before pagination. Next small slice: document organization; version grouping follows in M3. Earlier entries below are historical delivery notes.

### M2: document filename search — 29 November 2026

Added literal, case-insensitive filename search (160 characters maximum), clear-search control, no-match feedback and page reset when the query changes. Upload success clears the filter so the new PDF is visible. Existing auth, archive and download boundaries remain unchanged. No migration or dependency changes. API documentation and ADR 0006 describe the contract and simple query trade-off.

Verification: all 40 backend tests passed against PostgreSQL; expanded coverage checks casing, trimming, no matches, literal wildcard characters, length validation and filtering before pagination. Release build passed with zero warnings/errors. Frontend lint/build and all 4 unit tests passed. Browser testing found Git had converted the PDF fixture to CRLF on Windows; PDF files are now marked binary and the fixture's original bytes restored. Browser verification continues below.

Browser verification: all 3 targeted document tests passed at 375/768/1440px against an isolated Compose stack, covering no matches, case-insensitive filtering, clearing search and existing upload/download persistence. Axe checks passed and screenshots were visually inspected. The full 16-test browser suite was not rerun for this slice. `git diff --check` passed. Temporary test containers were removed with their volumes retained.

Limits: filename search is scoped to the selected matter; no PDF text indexing, folders or cross-matter document directory in this slice. No commit, push, merge or deployment performed.

### M2: private matter PDFs — 29 November 2026

Thin controllers delegate validation and response selection to DocumentService. Infrastructure parses PDFs and stores immutable originals, limited to 5 MiB and 200 pages. Uploads require Admin authentication and CSRF; downloads check the parent matter and disable caching. Archived matters reject access. UI includes pending, empty, error and retry states with paged listings. See API contracts and ADR 0006.

Verification: Docker Release build passed with zero warnings/errors; all 40 backend tests passed, including real PostgreSQL/HTTP persistence, byte/hash equality, CSRF, parent isolation, pagination and archived access. Frontend lint/build and all 4 unit tests passed. EF model-drift check passed. NuGet and npm audits reported no known vulnerabilities. All 16 Playwright tests passed against an isolated Compose stack, including invalid PDF recovery, persistence and exact-byte downloads at 375/768/1440px. Axe checks passed and screenshots were inspected at all three sizes. Fresh initialization and existing Compose database upgrade succeeded. `git diff --check` passed. The temporary test stack was stopped; its volumes retained. Hosted CI awaits an authorized push.

Limits: browser-native preview support varies; downloads remain available. No malware scanning, parser process isolation, storage quotas, duplicate-upload idempotency, version grouping or document search yet. PostgreSQL storage simplifies atomic writes but increases database/backup size. Native users must stop the API, run `dotnet run --project src/Lexora.Api -- --initialize` with their database settings, then restart. Compose users run `docker compose up --build --wait app`. No commit, push, merge or external deployment performed.

### M2: internal matter notes — 29 November 2026

Added an internal-notes section to matter details with plain-text bodies, authenticated author attribution, UTC timestamps and 25-item pages. Application validates and selects response classes; controllers only pass request/session data and map results. PostgreSQL retains notes and restricts foreign-key deletion. Runtime access is SELECT/INSERT only. Writes lock the active matter to serialize with archival. API contracts and trade-offs are documented in ADR 0005.

Executed verification:
- `docker compose --profile checks run --build --rm tests`: all 34 tests passed; Release build had zero warnings/errors. Checks cover server attribution despite forged JSON fields, persistence, validation, CSRF/authentication, pagination, matter isolation and archived writes.
- Frontend `npm run lint`, `npm run build`, `npm test`: passed; 4 unit tests passed.
- `npm run test:e2e` with `LEXORA_BASE_URL=http://127.0.0.1:5081` against an isolated Compose stack: all 13 tests passed. Notes tests cover failed-save draft recovery, persisted authors/times and literal rendering of HTML-like text at 375/768/1440px. Axe checks passed and screenshots were visually inspected at all three sizes.
- EF model-drift check: no pending model changes. Fresh initialization and existing local Compose database upgrade both succeeded. Normal app is healthy; isolated test stack removed.
- `git diff --check`: passed. Hosted CI awaits an authorized push.

Regression testing found an existing task checkbox could briefly revert before mutation notifications arrived; synchronous pending state now keeps feedback stable and restores the stored value after failure. The enlarged E2E suite paces sign-ins to respect the unchanged production rate limit.

Limits: no note edit/delete, Markdown, autosaved drafts or request idempotency. Closing the dialog loses an unsaved draft; retrying after a lost response may create a duplicate. Offset pages can shift under concurrent inserts. Archive/write locking has not had a dedicated concurrent-load test. For native development, stop the API, run `dotnet run --project src/Lexora.Api -- --initialize` with the same database settings, then restart. Nothing committed, pushed, merged or deployed externally.

M2 is underway. The first slice adds a searchable client directory with create and rename, wired from the React workspace through the application service to PostgreSQL. Existing Compose installations should rerun the updated initializer to grant client writes. Next slice: create and edit matters using the client directory.
M2 is underway. The client directory supports create, search and rename. Admins can now open a matter from a client's row. Existing Compose installations should rerun the updated initializer to grant the runtime role the required writes. Next slice: edit an existing matter.

Client slice verification: Release build passed with zero warnings. All 18 .NET tests passed against temporary PostgreSQL 17. Frontend production build and lint passed. All six Playwright tests passed against the native API, including persisted client edits and dashboard layout at 375, 768 and 1440 pixels. Compose runtime permissions were updated in the initializer; the Compose stack was not exercised in this run.

Milestone 1 is complete and awaiting review. The running workspace supports Admin sign-in, a persisted matter dashboard, read-only matter details, upcoming deadlines and sign-out. The seed contains five fictional clients and six matters. See [setup and review instructions](README.md), [API contracts](docs/API.md) and [ADR 0001](docs/decisions/0001-workspace-foundation.md).

### Verification on 27 November 2026

| Check | Executed result |
| --- | --- |
| Fresh Git clone of a temporary local snapshot, `node scripts/setup-demo.mjs`, `docker compose up --build --wait app` | Created new volumes and credentials. Migration and seed completed. App and database became healthy. Admin login succeeded. |
| Repeat `docker compose run --rm init`, then `docker compose up -d --force-recreate --no-deps --wait app` | The original authenticated session still worked. All six matter IDs, details and dates were identical after replacement. |
| `dotnet build Lexora.slnx -c Release`, `docker compose --profile checks run --rm tests` | Release build had zero warnings or errors. All 11 domain and PostgreSQL/HTTP tests passed, including while the seeded review app was running. |
| `dotnet ef migrations has-pending-model-changes` with the Infrastructure project and API startup project | No model drift, verified natively and in the Linux test image. Full command in README. |
| `npm ci`, `npm run lint`, `npm run build`, `npm test` | Clean installation, ESLint, TypeScript and Vite build passed. All four frontend unit tests passed. |
| `npm run test:e2e` | All five Playwright tests passed against the Compose app. Inspected dashboard screenshots at 375, 768 and 1440 px. The configured axe checks found zero violations on the sign-in and dashboard views. |
| `npm audit --audit-level=moderate`, `dotnet list Lexora.slnx package --vulnerable --include-transitive` | Registries reported zero known vulnerabilities. The generated local credentials were absent from the deliverable source scan. |
| PostgreSQL runtime-role privilege inspection, `docker compose ps` | Verified matter reads permitted, matter insertion and schema/database creation denied. App, database and optional Mailpit passed health checks. |

Integration tests caught a missing MVC antiforgery registration and incorrect login validation metadata. Browser checks caught lost keyboard focus after closing a matter. The final passing runs include all three fixes.

### Review boundary

The app models one shared practice. Sign-out revokes an administrator’s sessions across devices. Local Compose uses loopback HTTP and a host-protected key volume. The GitHub Actions workflow is configured and its constituent checks ran locally. A hosted Actions run awaits a future authorized push.

M2 is the next milestone after review, starting with persisted client and matter editing. Public action-scoped links, signing, email delivery and submission review remain scheduled in M3–M5.
### Architecture preference refactor — 28 November 2026

Completed within M1; M2 remains unstarted. See [ADR 0002](docs/decisions/0002-service-layer-organization.md).

- API now contains thin controllers and a small startup entry point. Hosting, middleware and Swagger setup moved to Infrastructure.
- Application now has `Service/AuthService`, `Service/DashboardService` and `Interfaces` for DI. Application owns login validation and dashboard query policy; Infrastructure executes Identity and SQL operations.
- DTOs moved to Domain as plain classes. Removed handwritten sealed classes/records and backend primary constructors. Preserved domain construction safeguards and database constraints.
- No API route/JSON contract or database schema changes. Preserved the existing local launch settings.

Executed verification:

| Command/check | Result |
| --- | --- |
| `dotnet build Lexora.slnx -c Release -m:1` | Passed, zero warnings/errors |
| `dotnet test Lexora.slnx -c Release --no-build -m:1` with `LEXORA_TEST_CONNECTION` pointing at a temporary PostgreSQL 17 cluster | All 17 tests passed: 12 domain/application cases and 5 PostgreSQL/HTTP cases |
| `dotnet ef migrations has-pending-model-changes --no-build --configuration Release --project src/Lexora.Infrastructure --startup-project src/Lexora.Api` | No model changes |
| Initializer against an empty temporary database, then initializer again | First migration/seed succeeded; repeat detected the existing migration and data |
| Frontend `npm run build`, `npm run lint`, `npm test` | Passed; four unit tests passed |
| Frontend `npm run test:e2e` with temporary API and `PLAYWRIGHT_CHANNEL=msedge` | All five tests passed, including three viewport sizes and accessibility checks |
| `git diff --check` | Passed |

Windows sandbox restrictions initially blocked frontend workers, .NET formatting helpers and integration-test event logging; those checks passed when rerun with approved access. Docker was stopped, so verification used an isolated temporary native PostgreSQL server rather than rebuilding the Docker image. Existing local application data was not used for tests. The container build and hosted CI were not rerun for this refactor.

## Priority
CI now splits CodeQL, Unit Tests and Lexora Project Checks across pushes and pull requests. A push to main also builds the runtime image and retains it as a workflow artifact for seven days. Deployment awaits a hosting decision.

Required end-to-end workflows first. Optional command palette, real-time SignalR, calendar and AI only if everything mandatory passes (prefer skipping AI).
### M2: open a matter

Admins can open a matter from the client directory and view it in Recent matters. The existing domain constructor and table support creation. The Compose initializer now grants the runtime role INSERT on Matters. After updating an existing Compose installation, rebuild the app image and rerun the initializer. Next PR: edit an existing matter.
### M2: edit a matter

Admins can edit title, practice, summary, priority, status and deadline from matter details using the shared matter form. Rebuild and run the Compose initializer to grant the runtime role update access to these fields. The next slice is archiving matters.
### M2: archive a matter

The detail dialog offers a confirmed archive action. A nullable UTC timestamp preserves existing records and distinguishes archiving from closing a matter. The initializer applies the migration and runtime permission. The archive is read-only through the current API. Next slice: a searchable matter register.
### M2: searchable matter register

Admins can browse non-archived matters beyond the dashboard's six recent files. The register searches title, reference and client name, filters by status, pages results and opens the existing detail dialog. Next slice: matter tasks.

### Merge repair: matter response contracts

Aligned matter create/edit/archive interfaces, services and thin controllers with SuccessfulResponse/ErrorResponse. Preserved search, archive idempotency and the storage concurrency result (a failed edit save returns 404). Added archive and search metadata to the central Swagger convention, plus regression assertions for missing archive targets and documented response contracts.

Verified: `docker compose build app` passed with zero backend warnings/errors and a successful frontend typecheck/build; `docker compose --profile checks run --build --rm tests` passed all 25 tests; `dotnet test Lexora.slnx -c Release --no-restore --filter 'Category!=Postgres' -m:1` passed 17 tests; frontend `npm run lint` and `npm test` passed (4 tests). The CI EF snapshot command reported no model changes. Windows sandbox process restrictions required rerunning native tests with approved access. Browser E2E and hosted GitHub Actions were not rerun for this repair.

### M2: matter tasks

Completed a small vertical slice with thin controllers, Application service/interfaces, plain Domain classes, PostgreSQL storage/migration and a responsive task section in matter details. Services return SuccessfulResponse/ErrorResponse. Archived matters reject task changes; a parent row lock serializes task writes with archive. Completion is idempotent, timestamps use server UTC, and task IDs are scoped to their matter. Session cleanup removes cached tasks. See API documentation and ADR 0004.

Executed verification:
- `docker compose --profile checks run --build --rm tests`: all 29 tests passed, zero build warnings/errors. Coverage includes persistence, CSRF/authentication, validation, cross-matter access, pagination, completion/reopening and archived writes.
- Frontend `npm run lint`, `npm run build`, `npm test`: passed; 4 unit tests passed.
- `npm run test:e2e` against a separate fresh Compose stack: all 10 tests passed, including task reload/completion/reopening at 375/768/1440px and axe accessibility checks. Screenshots inspected at all three widths. The original demo had changed seed records, so its initial browser run could not find the expected fixture. Browser testing also exposed delayed checkbox feedback, now fixed.
- EF `migrations has-pending-model-changes`: no drift. Fresh migration/seed and existing-database upgrade/startup both passed. Temporary browser-test stack removed; normal Compose app refreshed.
- `git diff --check`: passed. Hosted GitHub checks await an authorized push.

Limits: task title/date editing, deletion, assignees and reminders are outside this slice. Lists use offset pagination, so concurrent inserts can shift pages. The archive/write locking design has not had a dedicated concurrent-load test. Existing Compose installations must rebuild and run the initializer to apply the task migration and runtime grants (`docker compose up --build --wait app`). No commit, push, merge or deployment performed.

### CI browser navigation repair — 29 November 2026

The public signing page consumed URL fragments during module import, even on workspace routes. This erased the matter register and client directory selection after reload. Fragment consumption now runs only on `/sign`, and a browser regression test covers reload on both workspace pages. Frontend lint and build passed; the full Playwright suite passed against a rebuilt local Compose app. Hosted checks await a push.
