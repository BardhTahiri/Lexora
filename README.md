# Lexora

Lexora is a legal matter workspace for the Amanet take-home. It includes client and matter records, tasks, notes, PDF version history and client signing by invitation. The public landing page introduces the platform; choose **Open workspace** to sign in. The demo contains fictional data.

## Run the local demo

Install Docker with Compose v2 or newer and Node.js 22.22 (the version used by CI). Run these commands from the repository root.

```sh
node scripts/setup-demo.mjs
docker compose up --build --wait app
```

Open the [local workspace](http://127.0.0.1:5080). Sign in with **admin@lexora.example** and the value of **DEMO_ADMIN_PASSWORD** in the generated root `.env`. Each checkout generates its own credentials. The setup command preserves an existing file. Keep it with its database volume between runs.

The landing page is `/`, administrator access is `/workspace`, and invitation links remain `/sign#TOKEN`. Existing workspace hash bookmarks remain supported. The frontend presentation decision is documented in [ADR 0015](docs/decisions/0015-frontend-redesign.md).

The first build downloads the SDK, packages and base images. The initializer applies EF migrations and seeds the demo before the web service starts. Reopening the app preserves matter IDs, dates and the administrator’s password. `docker compose down` stops the services and retains named volumes. Use `LEXORA_PORT` in `.env` to change the host port if needed.

| Local surface | Purpose |
| --- | --- |
| [Workspace](http://127.0.0.1:5080) | Sign in, inspect matter summaries, review deadlines and sign out |
| [Swagger UI](http://127.0.0.1:5080/swagger) | Explore the development API and its cookie and CSRF contracts |
| [Readiness](http://127.0.0.1:5080/health/ready) | Verifies a read from the migrated matters table |
| [Mailpit](http://127.0.0.1:8025) | Local mail viewer, available with `docker compose --profile mail up -d --wait mailpit` |

### Try invitation delivery

After an invitation arrives, the signer opens its link, downloads the PDF, chooses Start signing, types the invited name twice and confirms consent. The Admin request list then shows Signed and offers Download signed PDF. The original version remains available. Signing is a demo electronic signature based on possession of the email link; the certificate page records the signer text and UTC time.

Set `LEXORA_SIGNATURE_EMAIL_ENABLED=true` in the root `.env`, then run `docker compose --profile mail up --build --wait app mailpit`. Prepare a signature request for a fictional recipient, then open the invitation from Mailpit. Use the configured loopback workspace address so the emailed link points to the same origin. The default workflow keeps sending disabled. Enabling the worker also processes valid requests already in the outbox.

To run the real Mailpit browser check, set `LEXORA_MAILPIT_URL=http://127.0.0.1:8025` and run `npm run test:e2e -- --grep Mailpit` in `frontend`. Set `LEXORA_BASE_URL` too if you changed the app port.

The same mail settings enable the optional recipient field in a matter's **Requests** tab. Use a fictional address to send an upload request or a correction to Mailpit. Lexora schedules one follow-up three days after the first successful send while the PDF is outstanding. Leave the recipient blank to share the link manually.

For SMTP on a native or hosted API, enable delivery with `SignatureEmail__Enabled=true` and configure `SignatureEmail__PublicOrigin`, `SignatureEmail__Host`, `SignatureEmail__Port`, `SignatureEmail__StartTls`, and `SignatureEmail__From`. Use `SignatureEmail__Username` and `SignatureEmail__Password` from the environment or secret store when the SMTP relay requires credentials. Outside development the SMTP setup requires a public HTTPS origin and STARTTLS.

For Sendcorex on Render, set these service environment variables:

| Variable | Value |
| --- | --- |
| `SignatureEmail__Enabled` | `true` |
| `SignatureEmail__Provider` | `sendcorex` |
| `SignatureEmail__From` | `notifications@lexora.art` or another sender on a verified domain |
| `SignatureEmail__PublicOrigin` | The HTTPS origin where the Lexora application is served |
| `SENDCOREX_API_KEY` | Sendcorex API key stored in Render |

The HTTPS sender uses the existing worker for signing invitations, upload requests, corrections and reminders. Local SMTP remains the default. On Render Free, the worker pauses while the service sleeps. A queued link can only be sent after a restart if the Data Protection keys used to encrypt it survived. Keep those keys in persistent storage where available. The transport itself needs no migration. Apply pending upload email migrations before starting the worker.

If you run the API with `dotnet run` and the frontend with Vite, start Mailpit with `docker compose --profile mail up -d --no-deps mailpit`. Its SMTP port is available only on your computer at `127.0.0.1:1025` (or `MAILPIT_SMTP_PORT` in `.env`). In the PowerShell terminal that starts the API, set `SignatureEmail__Enabled=true`, `SignatureEmail__PublicOrigin=http://localhost:5173`, `SignatureEmail__Host=127.0.0.1`, `SignatureEmail__Port=1025`, `SignatureEmail__StartTls=false`, and `SignatureEmail__From=invitations@lexora.example`. Then restart `dotnet run --project src/Lexora.Api --launch-profile Lexora.Api`. If you serve the frontend from another address, use that address as `PublicOrigin`. The root `.env` only configures Compose; it does not configure a native `dotnet run` process. A Prepared request already in the local database is picked up after the worker starts, provided its link has not expired or been revoked.

## Verify

With the demo running, execute the same checks used by CI. The .NET suite migrates a fresh, randomly named PostgreSQL schema, seeds it twice and removes its own schema at the end.

```sh
docker compose --profile checks run --build --rm tests
docker compose --profile checks run --rm --entrypoint dotnet tests ef migrations has-pending-model-changes --no-build --configuration Release --project src/Lexora.Infrastructure --startup-project src/Lexora.Api
cd frontend
npm ci
npm run lint
npm run typecheck
npm test
npm run build
npx playwright install chromium
npm run test:e2e
```

On Linux CI, use `npx playwright install --with-deps chromium`. Playwright reads the local demo password from the root `.env` and supports `LEXORA_BASE_URL` for an alternate port. Its browser tests cover login, reload, matter details, keyboard dismissal, logout, error recovery, empty data, session expiry and automated accessibility checks. Screenshots are written under the ignored `frontend/test-results` directory.

For native .NET development, use the SDK in `global.json`, run `dotnet restore --locked-mode` and `dotnet tool restore`. Set `LEXORA_TEST_CONNECTION` to a dedicated PostgreSQL database whose role can create test schemas, then run `dotnet test Lexora.slnx -c Release`. For frontend iteration, run `npm run dev` in `frontend` while Compose serves the API on port 5080. Vite proxies same-origin API requests.

## Repository guide

| Path | Responsibility |
| --- | --- |
| `src/Lexora.Domain` | Client/matter models, model safeguards and plain DTO classes in `DTOs` |
| `src/Lexora.Application` | Use cases and validation in `Service`; service and infrastructure contracts in `Interfaces` |
| `src/Lexora.Infrastructure` | Database connection, EF mapping/migrations, Identity, seed, query execution, middleware and OpenAPI setup |
| `src/Lexora.Api` | Thin MVC controllers and the small `Program.cs` entry point |
| `frontend/src` | React session handling, accessible login and workspace views |
| `tests/Lexora.Tests`, `frontend/e2e` | Domain, PostgreSQL/HTTP and browser checks |
| `compose.yaml`, `Dockerfile`, `.github/workflows/ci.yml` | Local stack, reproducible builds and CI |

The dashboard definition and initialization trade-offs are recorded in the [architecture decision](docs/decisions/0001-workspace-foundation.md). The [API guide](docs/API.md) explains session handling and response semantics. [PLANS.md](PLANS.md) records the milestone boundary and verification results.

The [service-layer refactor](docs/decisions/0002-service-layer-organization.md) explains the current backend layout and dependency injection. A request flows from controller to application service to an infrastructure implementation. Domain remains independent of ASP.NET, Identity and EF Core.

## Local operations and limits

- If initialization fails, inspect `docker compose logs init`. Correct the connection or seed configuration and run `docker compose up --wait app` again. Changing a password in `.env` does not rotate an existing PostgreSQL or Identity password.
- The app and Mailpit bind to loopback. PostgreSQL is internal to Compose. The local environment permits HTTP and exposes Swagger. A hosted installation needs HTTPS, host allowlisting, protected key storage, managed secrets, database backups and a recovery procedure.
- A named volume stores data-protection keys across app restarts. A separate private volume reserves space for the PDF workflows. Email and file operations begin in later milestones.
- The demo models one shared practice. Dates use UTC for the dashboard and date-only values for deadlines. Seed deadlines are relative to the first initialization and naturally age. M2 adds editing, search, tasks, notes and PDF handling. M3–M5 cover client links, signing and external submissions.

The architectural photograph is by Carol M. Highsmith. The Library of Congress lists no known restrictions on publication. Fonts and photography are served locally. [Library of Congress collection record](https://www.loc.gov/item/2011632073/)
