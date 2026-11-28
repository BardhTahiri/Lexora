# ADR 0001 · A single application and private data store

Accepted for Milestone 1, 26 November 2026.

## Application boundary

One ASP.NET process serves both the built React application and the MVC API. The browser has one origin and the session cookie stays HttpOnly. Controllers handle transport, Application defines the session and dashboard contracts, Domain owns matter invariants, and Infrastructure implements the contracts with Identity and EF Core. The API composition root wires the infrastructure. The same container has a separate initialization command so the web process can run with a restricted database role.

## Identity and privacy

The workspace represents one practice whose administrators share access. The fallback policy requires the Admin role. Session bootstrap, login, readiness and static assets have explicit public entry points. Identity hashes passwords and validates the security stamp on every authenticated request. Sign-out changes the stamp, invalidating the administrator’s other sessions as well. This adds database reads and makes immediate revocation straightforward for the take-home. The cookie has a fixed four-hour lifetime.

The browser fetches an identity-bound antiforgery token immediately before each POST, including sign-in. No cross-origin API access is enabled. Five failed checks lock the account for 15 minutes. The per-IP sign-in limiter allows 12 attempts per minute per app instance. A multi-instance host would need a shared rate-limit policy. The local HTTP exception requires both the Development environment and an explicit setting. The runtime receives the application database password. Only the initializer receives owner and bootstrap credentials.

## Storage and consistency

PostgreSQL enforces required fields, unique matter references, valid status and priority, client foreign keys and a deadline on or after the UTC opening date. Deleting a client with matters is restricted. EF migrations own the schema. The Compose database bootstrap creates an unprivileged runtime role. Initialization grants it reads of the M1 tables and the Identity user updates needed for lockout and session revocation.

Migration runs before seeding. A transaction and a PostgreSQL advisory lock serialize demo initialization. A failed seed rolls back its accounts and matter graph. Existing accounts retain their passwords and sample records are inserted only into an empty client register. Reapplying migrations and setup preserves existing records. The API starts after successful initialization, and readiness reads a migrated table.

The dashboard returns at most six recent matters and four upcoming deadlines. A repeatable-read transaction makes its counts and rows agree at one point in time. Stable reference ordering breaks ties. Date-only deadlines avoid time-zone drift. Open includes matters in review. The seven-day count includes today and the next six UTC calendar dates. Closed matters and past deadlines stay out of the upcoming list.

## Milestone boundary

Admin editing and document storage APIs enter with their M2 workflows. Later migrations will grant the runtime role only the additional privileges each workflow needs. Public upload and signing routes will require separate action-scoped credentials. File storage is outside the static web root. The local key volume relies on host filesystem protection. Deployment, backup recovery and managed key encryption require separate review.
