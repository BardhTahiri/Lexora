# Lexora API

## Matter activity

`GET /api/matters/{matterId}/activity?page=1` returns `{ items, hasNext }` for an active matter, newest first, up to 25 per page. Each item has `id`, `kind`, UTC `createdAt`, and nullable `label`. It records document upload, rename and version changes, client upload requests and review decisions, task creation, completion and reopening, signature requests and revocations, and completed Admin and client signatures. Requires Admin authentication. Invalid pages return 400. Unknown and archived matters return 404. The response uses no-store.

## Admin notifications

`GET /api/notifications?page=1` returns `{ items, unreadCount, hasNext }` for active matters. Each item has `id`, `matterId`, `matterTitle`, `kind`, `createdAt`, and nullable `readAt`. Kinds are `client-uploaded` and `client-signed`. Results are newest first, with up to 25 items per page. The count covers the whole filtered feed. The optional `matterId` query filters notifications to one matter.

`POST /api/notifications/{id}/read` requires a CSRF token and returns 204. Repeated calls preserve the first read timestamp. Missing notifications and notifications on archived matters return 404. Both routes require the Admin session and use no-store responses. Read status is shared across the workspace and leaves the linked request or signature status intact.

## Client PDF upload requests

Admin routes live at `/api/matters/{matterId}/upload-requests`. Writes require a CSRF token. All responses are marked no-store.

| Method | Route | Input | Success |
| --- | --- | --- | --- |
| GET | Admin base | Optional `page`, starting at 1 | 200 with `items` and `hasNext`. Each item has `id`, `label`, `expiresAt`, `status`, and nullable `documentId`. |
| POST | Admin base | JSON `{ label, email? }` | 201 with `{ token }`, available only in this response. |
| POST | Admin base + `/{id}/revoke` | None | 204. Existing submissions are retained. |
| POST | Admin base + `/{id}/review` | `{ decision: "accept" }` or `{ decision: "correct", instructions, email? }` | 204 for acceptance, or 201 with a fresh `{ token }` for a correction. |
| POST | `/api/public/upload/inspect` | JSON `{ token }` | 200 with the requested document label. |
| POST | `/api/public/upload` | Multipart `token` and `file` | 204 after the PDF is stored and the link is redeemed. |

The workspace gives the Admin an `/upload#TOKEN` link to share privately. The public page removes the fragment before making requests. Public endpoints require no cookies and are rate limited. Invalid, expired, revoked, redeemed and archived links return 404. Invalid PDFs return 400, and oversized requests can return 413. The same 5 MiB, 200-page and unencrypted PDF limits apply as for workspace uploads. An Admin can preview a submitted PDF in Requests or sign its version through the existing Signatures workflow.

Each submitted request accepts one review decision and records the review time. A request that is already reviewed or has no submission returns 409. A missing request, wrong matter or archived matter returns 404. Correction instructions are required and limited to 1000 characters. The correction link expires after seven days and the public preview includes its `correctionInstructions`. Admin list items include nullable `reviewedAt`, `correctsRequestId` and `correctionInstructions`. The replacement is stored as a new linked submission, preserving the original PDF and review outcome.

When email is enabled, an optional recipient queues email as part of creating the request. The list includes `emailEnabled`, and each item includes `recipientEmail`, `emailPending`, `emailSentAt`, `reminderSentAt` and `emailFailedAt`. Entering an email with delivery disabled returns 409. Clients see only the existing upload preview fields. A reminder is due three days after the first accepted send if the PDF is still outstanding and the link remains valid. Mail acceptance and inbox delivery are separate events.

## Administrator signing

`/api/matters/{matterId}/documents/{documentId}/admin-signature` identifies one exact PDF version. All routes require an Admin session and an active matter, return `Cache-Control: no-store`, and reject a document from another matter with 404. POST also requires the session's CSRF token.

| Method | Route | Input | Success |
| --- | --- | --- | --- |
| POST | Base route | `{ "typedSignature": "Avery Morgan", "consent": true }` | 201 `{ documentId, signerName, signedAt }` |
| GET | Base route | None | 200 with the same signer and UTC timestamp |
| GET | Base route + `/pdf` | None | 200 signed `application/pdf` attachment |

The typed signature must match the authenticated Admin's display name, ignoring case. The server derives the signer and Admin user ID from the validated session, never from the request body. Missing consent or a mismatch returns 400. A version already signed by a client or Admin, or with an active client invitation, returns 409. Missing or archived records return 404. No session returns 401. A successful signature appends a certificate page, stores the signed PDF and both SHA-256 hashes in PostgreSQL, and leaves the source PDF unchanged. A database constraint requires each signed record to identify either a client invitation or an Admin user. Only one signed record can exist per version. In the workspace, open a matter's Signatures tab, choose a document version and open its Signature requests panel to sign or download the Admin-signed PDF.

## Public signature review

`POST /api/public/signature/inspect` accepts `{ "token": "64 hexadecimal characters" }` without an Admin session or CSRF cookie. A valid token returns 200 with `signerName`, `documentName`, `version`, `expiresAt`, and nullable `signedAt`. Malformed, unknown, expired, revoked or archived links return the same 404. The endpoint disables caching and limits attempts by IP. The token belongs in the request body, not the URL path. The `/sign#TOKEN` page reads and immediately removes the fragment before calling this endpoint. Inspection does not mark the request Viewed or start signing.

`POST /api/public/signature/pdf` accepts the same JSON and checks the invitation again on every download. It returns 200 with the original `application/pdf` bytes as an attachment, including when later versions exist. It shares the inspection endpoint's 404 behavior, IP rate limit and no-store policy. Both endpoints reject invalid JSON with 400, oversized bodies with 413 and rate-limited requests with 429. The first successful download records `ViewedAt`; retries preserve its timestamp. Inspection remains read-only.

`POST /api/public/signature/start` accepts `{ "token": "..." }` and records `StartedAt` once for an active, unsigned invitation. `POST /api/public/signature/complete` accepts `{ "token": "...", "signerName": "...", "typedSignature": "...", "consent": true }`. The invited name must match, ignoring case. Completion requires a prior Start, an active matter and a valid invitation. It appends a certificate page, saves the signed PDF and both SHA-256 hashes, and records `SignedAt` in one transaction. A second completion returns 409. Missing consent or mismatched name returns 400. Invalid, expired or revoked links return 404. Both routes are rate limited.

The authenticated Admin can download `GET /api/matters/{matterId}/documents/{documentId}/signature-requests/{id}/signed-pdf`. It returns the signed PDF as an attachment, or 404 for a missing record or archived matter. The original version stays available through the document route.

Starting requires a prior successful PDF download. The typed signature must match the signer name, ignoring case. Inspection also returns nullable `signedAt` so a client who reopens the invitation sees its completed state.

## Signature request preparation

Newly created requests generate a 256-bit link token. Its SHA-256 hash is stored with the request and the encrypted raw token is staged atomically in `EmailOutbox`. Neither value appears in any API response. The optional background worker sends the reserved link to the signer by email. Legacy requests without a token can be revoked and replaced.

All routes require an Admin session and an active matter, and disable caching. POST requires `X-CSRF-Token`. The base route is `/api/matters/{matterId}/documents/{documentId}/signature-requests`; documentId identifies the exact PDF version.

| Method | Route | Input | Success |
| --- | --- | --- | --- |
| GET | Base route | None | 200 array of latest 25 requests, newest first with ID tie-breaker |
| POST | Base route | `{ signerName, email }` | 201 request details |
| POST | Base route + `/{id}/revoke` | None | 204; repeated revocation preserves its timestamp |

Details contain `id`, `documentId`, `signerName`, `email`, `expiresAt`, nullable `sentAt`, and `status` (Prepared, Sent, Delivery failed, Expired, Revoked). Sent means SMTP accepted the email. A failed request still occupies the slot until it is revoked or expires. Names are trimmed, required, limited to 120 characters; email is trimmed, syntax-validated and limited to 254 characters. Control characters are rejected. Expiry is seven days from server UTC creation. Invalid input returns 400, wrong/missing/archived parent returns 404, an existing active request for this version returns 409. A missing session returns 401; a non-Admin returns 403.

## Matter documents

### Version history

`GET /api/matters/{matterId}/documents/{id}/versions?page=1` returns `{ items, hasNext }`, up to 25 versions newest-first. Each item includes `id`, `version`, `name`, `size`, `createdAt`. Any version ID in a family may be used to open its history.

`POST /api/matters/{matterId}/documents/{id}/versions` accepts multipart field `file` and returns 201 with the new version metadata. Admin session, CSRF and the existing PDF limits apply. Invalid PDFs return 400, excessive size 413, wrong parent/missing/archived documents 404. Concurrent uploads are serialized and receive different version numbers. Retries are not idempotent.

The main listing/search now returns only the latest version in each family and includes `version`. Existing content URLs still return their exact original version. Only the latest version can be renamed; renaming a superseded version returns 404. History and content reads require an active matter and Admin session.

`PUT /api/matters/{matterId}/documents/{id}/name` accepts `{ name }`, requires Admin authentication and CSRF, and returns 204. Names are trimmed, 5–160 characters, must end in .pdf, and cannot contain control characters or path separators. Invalid input returns 400; unknown document, wrong parent or archived matter returns 404. Renaming preserves content and hash; concurrent renames use the last committed name.

Optional `search` on the listing route matches a case-insensitive literal filename substring within the selected matter. Outer whitespace is trimmed; empty search returns all documents. Search is limited to 160 characters (400 otherwise), and filtering happens before pagination. Characters such as `%` and `_` are literal, not wildcards. Search reads metadata only, not PDF text.

All routes require an Admin session and an active matter. Responses disable caching. POST additionally requires `X-CSRF-Token`.

| Method | Route | Input | Success |
| --- | --- | --- | --- |
| GET | `/api/matters/{matterId}/documents` | `page`, default 1; optional `search` | 200 `{ items, hasNext }`; items contain `id`, `name`, `size` (bytes), `createdAt` |
| POST | `/api/matters/{matterId}/documents` | multipart/form-data field `file` | 201 document metadata |
| GET | `/api/matters/{matterId}/documents/{id}` | optional `download=true` | 200 original application/pdf bytes; attachment filename when downloading |

Files must have a .pdf filename (maximum 160 characters after removing path components), contain a parseable unencrypted PDF with 1–200 pages, and be at most 5 MiB. Upload bodies have a 6 MiB transport limit to allow multipart overhead. Invalid files/pages return 400, oversized files 413, missing/archived matter or wrong document parent 404, missing session 401, non-Admin session 403. Lists sort newest first with ID tie-breaker. Originals are retained without edit/delete endpoints. See ADR 0006 for storage and security limitations.

## Internal notes

Both endpoints require an Admin session and return `Cache-Control: no-store`. POST also requires `X-CSRF-Token`.

| Method | Route | Input | Success |
| --- | --- | --- | --- |
| GET | `/api/matters/{matterId}/notes` | Optional `page`, default 1 | 200 `{ items, hasNext }`, up to 25 notes |
| POST | `/api/matters/{matterId}/notes` | `{ body }` | 201 `{ id, body, authorName, createdAt }` |

Body must contain non-whitespace text and be at most 4000 characters. Outer whitespace is trimmed; internal line breaks are preserved. Author identity and UTC creation time come from the server, never the request. Reads order by creation time descending, then ID. Invalid input/page returns 400; missing or archived matter returns 404; unauthenticated callers receive 401 and non-admin callers 403. Notes are internal to the shared practice and cannot be edited/deleted through this API. A failed or lost-response POST retry may create another note; POST is not idempotent.

## Matter tasks

All task endpoints require an Admin session; writes require `X-CSRF-Token`. Routes are scoped to an active (non-archived) matter. Missing/archived matters or a task belonging to another matter return 404.

| Method | Route | Body / query | Success |
| --- | --- | --- | --- |
| GET | `/api/matters/{matterId}/tasks` | `page` defaults to 1 | 200 `{ items, hasNext }`, 25 tasks per page, newest first with ID tie-breaker |
| POST | `/api/matters/{matterId}/tasks` | `{ title, dueDate? }` | 201 `{ id, title, dueDate, completedAt }` |
| PUT | `/api/matters/{matterId}/tasks/{id}/completion` | `{ completed: true/false }` | 204 |

Title is required, trimmed and limited to 160 characters. Due dates are optional calendar dates (`YYYY-MM-DD`); past dates are allowed for recording overdue work. Completion timestamps are server UTC. Repeating completion preserves its timestamp; reopening clears it. Invalid input returns 400. Tasks are retained when a matter is archived. This slice does not include task editing, deletion or reminders.

Client and matter writes use `SuccessfulResponse` and `ErrorResponse` internally. The HTTP contracts below are unchanged: successful data is returned directly, 204 has no body, and errors use ProblemDetails. Swagger response declarations are centralized in `Infrastructure/OpenApi/ResponseConvention.cs`.

The API and React application share an origin. The development OpenAPI document is available at [Swagger JSON](http://127.0.0.1:5080/swagger/v1/swagger.json). The [Swagger UI](http://127.0.0.1:5080/swagger/) can use the same browser cookies as the workspace.

| Method | Route | Caller | Success |
| --- | --- | --- | --- |
| GET | `/api/auth/csrf` | Any | 200 with `{ "token": "…" }` and an HttpOnly antiforgery cookie |
| POST | `/api/auth/login` | Anonymous with CSRF | 200 with `displayName` and `email`. Sets an HttpOnly session cookie |
| GET | `/api/auth/session` | Admin | 200 with the signed-in administrator’s display name and email |
| POST | `/api/auth/logout` | Admin with CSRF | 204. Clears the browser cookie and revokes the administrator’s sessions |
| GET | `/api/dashboard` | Admin | 200 with UTC `asOf`, aggregate counts and bounded lists |
| GET | `/health/ready` | Any | 200 with `{"status":"ready"}` after a successful database read, or 503 |

## Session flow

1. Fetch the CSRF endpoint and retain its cookie. Put the returned request token in the `X-CSRF-Token` header of the following POST.
2. Post JSON containing `email` and `password` to the login endpoint. A generic 401 covers invalid credentials, lockout and ineligible users. Request validation and CSRF failures return 400. The sign-in rate limit returns 429 and an oversized request can return 413.
3. Read the session and dashboard with the same cookie jar. Private responses specify `Cache-Control: no-store`. A missing or expired session returns 401. A principal without the required role returns 403.
4. Fetch CSRF again after login, then POST to logout. A request token obtained under the anonymous identity cannot authorize an authenticated mutation. Authentication errors use HTTP status codes that the UI can handle in place. API validation and error responses use Problem Details.

## Dashboard fields

`pendingActions` contains four groups with `kind`, `count`, and `items`. The groups cover submitted PDFs awaiting review (`review`), unexpired and unrevoked requests awaiting a PDF (`upload`), unexpired and unrevoked unsigned requests (`signature`), and incomplete tasks (`task`). The groups exclude closed and archived matters. Each item has `id`, `matterId`, `matterTitle`, `label`, and nullable `dueDate` and `expiresAt`. Counts cover all matches. The overview displays up to five per group. Reviews are ordered by request creation time, requests by expiry, and tasks by due date with undated tasks last. The feed includes live request states even when email delivery failed, so staff can open the request and follow up. Reading a notification leaves pending work in place.

| Field | Meaning |
| --- | --- |
| `asOf` | Server’s UTC calendar date, in `YYYY-MM-DD` format |
| `openMatters`, `clients` | All non-closed matters and all registered clients |
| `dueInSevenDays` | Non-closed matters with a deadline between today and today + 6 days inclusive |
| `recentMatters` | Up to six summaries ordered by opening instant descending, then reference ascending |
| `upcomingDeadlines` | Up to four non-closed matters with deadlines on or after today, ordered by deadline then reference |

A summary contains `id`, `reference`, `title`, `client`, `practice`, `summary`, `status`, `priority`, `openedAt` and nullable `deadline`. Status values are `open`, `inReview` and `closed`. Priority values are `normal` and `high`. Empty workspaces return zero counts and empty arrays. Counts cover the whole practice even when a list reaches its display limit.
## Client directory

All three endpoints require the Admin session. POST and PUT also require a fresh `X-CSRF-Token`.

| Method and path | Request | Success |
| --- | --- | --- |
| GET /api/clients | Optional `search` (literal case-insensitive substring, up to 160 characters) and `page` (starts at 1) | 200 with up to 25 objects containing `id` and `name`, ordered by name then ID |
| POST /api/clients | JSON object with `name` | 201 with the assigned ID and trimmed name |
| PUT /api/clients/{id} | JSON object with `name` | 204 after saving the name |

A blank name or input longer than 160 characters returns 400. A missing client on edit returns 404. IDs identify clients even when names match. Concurrent renames use the last committed value.
## Open a matter

`POST /api/clients/{clientId}/matters` requires an Admin session and CSRF header. Send `title` (1–160 characters), `practice` (1–64), `summary` (1–1000), optional `priority` (`normal` by default or `high`) and optional `deadline` (YYYY-MM-DD). The service assigns the reference, Open status and UTC opening time. A deadline before the UTC opening date returns 400. A missing client returns 404. Success returns 201 with the new matter ID as a JSON string.
## Edit a matter

`PUT /api/matters/{id}` accepts the opening form fields plus required `status` (open, inReview or closed). A null deadline clears it. Dates on or after the original UTC opening date are valid. Admin authentication and a CSRF token are required. Success returns 204, invalid input returns 400 and an unknown ID returns 404. Client, reference and opening date are read-only. Concurrent edits to the same field use the last committed value.
## Archive a matter

`POST /api/matters/{id}/archive` requires an Admin session and CSRF token. A successful request returns 204 and records the UTC archive time. Repeated requests return 204 and preserve the first timestamp. Unknown IDs return 404. Dashboard counts and lists exclude archived matters. Editing an archived matter returns 404. Archiving preserves the client association and matter status.
## Matter register

`GET /api/matters` requires an Admin session. Optional query parameters are `search` (up to 160 characters, literal case-insensitive substring of title, reference or client name), `status` (open, inReview or closed), `priority` (normal or high), `sort` (newest, oldest, title or deadline), and `page` (starts at 1). Filters and sorting apply before pagination. The response contains `items` with up to 25 dashboard-format matter summaries and `hasNext`. Results exclude archived matters. The default sort is newest first. Deadline sort puts undated matters last. Every sort uses the reference as a tie breaker.

`GET /api/matters/{id}` requires an Admin session. It returns the same summary as the register without caching. Unknown and archived matters return 404.
