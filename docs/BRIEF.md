# Product brief — Lexora (proposed name)
Deadline: 2026-12-03 23:59 CET. Evaluation: UI/UX 35%, backend/data integrity 35%, system design/code quality 30%.
## Mandatory scope
- Secure Admin workspace for matters and client records; create/edit/archive matters, status, priority, key dates and deadlines.
- Matter tasks, internal notes and outstanding actions; search/filter matters, clients and documents.
- PDF upload, preview, download, organization and previous versions.
- Secure external document requests; client uploads into correct matter; Admin review, corrections, outstanding requirements.
- Admin signing including client submissions; external client signing by emailed secure link, no account.
- Email document requests, signature invitations and relevant follow-ups; Sent, Viewed, Started, Signed progression.
- Admin notifications for responses, signing and pending actions; dated matter activity history.
- Preserve signed PDF, signer information and timestamps. Expiry, revocation and action-scoped access for signing and upload links.
- One signer per PDF; no client accounts or external signing platforms; fictional data only.
- Submission: Git repository with tests, demo Admin credentials, seeded fictional matters, README setup and limitations; hosted demo optional. Email links to artin.a@amanets.com, copy rinesa.g@powerpolicies.com; subject Task Submission - [Full Name]. Private repository reviewer username unspecified.
## Proposed decisions (not mandatory)
ASP.NET Core Web API, EF Core/PostgreSQL, React/TS/Vite, Tailwind/shadcn, TanStack Query, Identity cookie auth, OpenAPI, PDF.js, PDFsharp (verify compatibility), SMTP with Mailpit locally, private storage abstraction, xUnit/integration tests, Playwright, Docker Compose and GitHub Actions. Pin supported versions. Use local private volume for demo if persistent; hosted private object storage if needed.
Entities: Admin, Client, Matter, Task, Note, Document, immutable DocumentVersion, UploadRequest, Submission, SignatureRequest, SignedRecord, ActivityEvent, Notification, EmailOutbox. Explicit state transitions and FK/unique constraints. One completed signer per document version; prevent inviting a second signer for an already signed PDF; define version/re-sign semantics in ADR. Never overwrite original PDF.
Signing: review exact immutable PDF, confirm name and consent, typed/drawn signature, append certificate page server-side without changing source. Store original/output SHA-256, UTC timestamps and signer information. This is a demo electronic signature, not certified cryptographic signing or legal compliance. Bearer email link possession is not verified identity.
Use action-scoped random expiring tokens, hash at rest, redact request paths, avoid third-party scripts/referrer leaks on public routes. No state mutation from email scanner GET; record Viewed via explicit user interaction. Handle duplicate/concurrent completion and storage/email failures. See skills.
UI: calm forest/ivory palette, restrained gold accent, Inter, clear hierarchy; dashboard, matters, clients, documents, signatures, tasks, notifications, public sign/upload. Matter detail tabs: overview/documents/tasks/notes/requests/activity. Mobile-friendly client flows. No decorative fake metrics or dead buttons.
