# Lexora

Lexora is a legal matter and document signing workspace built for the Amanet Full-Stack Engineer take-home assignment. A firm administrator manages clients, matters, and PDFs. External clients upload requested documents and sign a specific PDF version through an expiring link, without creating an account. The demo uses fictional legal matters.

![Lexora landing page with the Open workspace button and a lease agreement preview](docs/ui-review/landing.png)

## Run the demo

Install Docker with Compose v2 and Node.js 22.22. From the repository root, generate the local configuration and start the app.

```sh
node scripts/setup-demo.mjs
docker compose up --build --wait app
```

Open the [workspace](http://127.0.0.1:5080/workspace). Sign in as **admin@lexora.example** using the value of `DEMO_ADMIN_PASSWORD` in your local `.env`.

The initializer applies EF Core migrations and seeds demo matters before the API starts. The setup script generates a unique Admin password per checkout and preserves an existing `.env`. Keep that file private. `docker compose down` stops the stack and retains its named volumes.

| Local URL | Purpose |
| --- | --- |
| [127.0.0.1:5080](http://127.0.0.1:5080) | Public landing page |
| [127.0.0.1:5080/workspace](http://127.0.0.1:5080/workspace) | Admin sign-in and matter workspace |
| [127.0.0.1:5080/swagger](http://127.0.0.1:5080/swagger) | Development Swagger UI |
| [127.0.0.1:5080/health/ready](http://127.0.0.1:5080/health/ready) | API and database readiness |

Adjust `LEXORA_PORT` in `.env` if port 5080 is in use.

## Reviewer walkthrough

1. **Manage a matter.** Open the **Matter register**, search by title, reference, or client, and filter by status or priority. Open a seeded matter and add a task with a due date and a private note. The **Clients** directory supports client creation, editing, and opening matters.
2. **Work with PDFs.** In **Documents**, upload a sample PDF such as [the test fixture](frontend/e2e/fixtures/brief.pdf). Search by filename, preview or download it, then upload a new version. The original remains accessible in version history.
3. **Request and review a client document.** In **Requests**, enter a document label and create the upload link. Copy it into a private browser window and submit a PDF. As Admin, review the submission and accept it or request a correction. A correction creates a new link and preserves the first submission. The dashboard tracks outstanding work.
4. **Sign as Admin.** From **Signatures**, select a PDF version, review it, type your displayed account name, and confirm consent. For client signing by email, see [Local email and client signing](#local-email-and-client-signing).
5. **Verify the record.** Download the signed PDF and check its signer and UTC timestamp. The Admin bell shows client uploads and signatures. The matter’s **Activity** tab records dated document, task, and signing events. Revoke an unused link to test how the public page handles an unavailable request.

## Screenshots

![Lexora practice overview showing recent fictional matters, status badges, and upcoming deadlines](docs/ui-review/practice-overview.png)

| Workspace view | Desktop | Phone |
| --- | --- | --- |
| Clients | [Desktop](docs/ui-review/after-clients-1440.jpg) | [Phone](docs/ui-review/after-clients-390.jpg) |
| Matter register | [Desktop](docs/ui-review/after-register-1440.jpg) | [Phone](docs/ui-review/after-register-390.jpg) |
| Matter workspace | [Desktop](docs/ui-review/after-matter-1440.jpg) | [Phone](docs/ui-review/after-matter-390.jpg) |
| Documents | [Desktop](docs/ui-review/after-documents-1440.jpg) | [Phone](docs/ui-review/after-documents-390.jpg) |
| Signatures | [Desktop](docs/ui-review/after-signatures-1440.jpg) | [Phone](docs/ui-review/after-signatures-390.jpg) |
| Tasks | [Desktop](docs/ui-review/after-tasks-1440.jpg) | [Phone](docs/ui-review/after-tasks-390.jpg) |
| Notes | [Desktop](docs/ui-review/after-notes-1440.jpg) | [Phone](docs/ui-review/after-notes-390.jpg) |

## Architecture and data integrity

- **Frontend** uses React, TypeScript, Vite, Tailwind CSS, and TanStack Query.
- **Backend** uses ASP.NET Core MVC controllers and OpenAPI. Controllers delegate to application services, which depend on domain models and storage interfaces. Infrastructure supplies Entity Framework Core, PostgreSQL, ASP.NET Core Identity, PDF processing, and email delivery.
- **Access control** uses an Admin session cookie and antiforgery validation for Admin writes. Public upload and signing tokens are action-scoped, hashed for lookup, and checked for expiry, revocation, and matter access.
- **Documents** retain original PDF bytes and previous versions. A unique database constraint allows one completed signer per PDF version. Signing stores a separate PDF with a certificate page, the signer, UTC time, and SHA-256 hashes.
- **Email** uses an outbox with retries. A prepared invitation is queued, and **Sent** means the mail provider accepted it. An outstanding upload can receive one reminder three days after the initial accepted send.

See [Swagger](http://127.0.0.1:5080/swagger) for the API contract and [GitHub Actions](.github/workflows/ci.yml) for the project checks.

## Run the tests

Start the local stack first. Backend integration tests use isolated PostgreSQL schemas. Playwright reads the generated demo password from `.env`.

```sh
docker compose --profile checks run --build --rm tests
docker compose --profile checks run --rm --entrypoint dotnet tests ef migrations has-pending-model-changes --no-build --configuration Release --project src/Lexora.Infrastructure --startup-project src/Lexora.Api
cd frontend
npm ci
npm run lint
npm run build
npm test
npx playwright install chromium
npm run test:e2e
```

To include Mailpit browser scenarios, add `LEXORA_MAILPIT_URL=http://127.0.0.1:8025` to the local `.env` and run `npm run test:e2e -- --grep Mailpit` with email enabled. Set `LEXORA_BASE_URL` if the app is running on a different port. On Linux CI, install Chromium with `npx playwright install --with-deps chromium`.

For native development, install the .NET SDK pinned in `global.json` and use `Lexora.sln` in Visual Studio or `Lexora.slnx` with the CLI. The Vite dev server proxies API requests to the native API on port 5000.

## Limits and hosting

- The demo models one firm and one administrator role. Clients access only their requested action through the link. Each signing or upload link expires after seven days unless revoked sooner.
- The typed signature is a demo electronic-signature workflow. Link possession alone provides no independent identity verification. The certificate page is a record of the transaction and does not create a cryptographic digital signature.
- Uploads accept parseable, unencrypted PDFs up to 5 MiB and 200 pages. PDF validation provides structural checks only. PostgreSQL stores the PDF bytes and metadata together, which simplifies database consistency and increases database and backup size.
- Local HTTP and Swagger are for development. Hosted operation requires HTTPS, persistent Data Protection keys, managed secrets, and database backups. On hosting plans that suspend the app, queued email waits for the application to resume.
- For hosted email, set `SignatureEmail__Enabled=true` and `SignatureEmail__PublicOrigin` to the public HTTPS origin. For Sendcorex, set `SignatureEmail__Provider=sendcorex`, `SignatureEmail__From` to a verified sender, and `SENDCOREX_API_KEY` in the hosting secret store. For SMTP, set `SignatureEmail__Host`, `SignatureEmail__Port`, `SignatureEmail__From`, `SignatureEmail__StartTls=true`, and relay credentials when required.

### Local email and client signing

The default local launch has email delivery disabled. You can share upload links manually and sign as Admin. Emailed client signing invitations, upload requests, corrections, and reminders need an email transport.

For local testing, set `LEXORA_SIGNATURE_EMAIL_ENABLED=true` in `.env` and run `docker compose --profile mail up --wait app mailpit` after the initial build. Mailpit catches messages locally. Set `LEXORA_SIGNATURE_EMAIL_ENABLED=false` to disable email again.

Prepare a client signing invitation for an unsigned PDF version using a fictional address such as `client@example.test`. Open the invitation from [Mailpit](http://127.0.0.1:8025) in a private browser window. Download the PDF, select **Start signing**, enter the invited name as prompted, and confirm consent. The request progresses through **Sent**, **Viewed**, **Started**, and **Signed**.

Architectural photograph by Carol M. Highsmith. The Library of Congress lists no known restrictions on publication. [Collection record](https://www.loc.gov/item/2011632073/)
