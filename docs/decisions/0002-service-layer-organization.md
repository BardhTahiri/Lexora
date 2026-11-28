# ADR 0002: Explicit application services and simple classes

Date: 2026-11-28. Status: accepted for the requested M1 refactor.

## Decision

The candidate prefers a familiar service/interface layout that is easy to explain in the interview. This supersedes the feature-folder organization in ADR 0001 where applicable.

- API contains MVC controllers, configuration files and the minimal executable entry point. Controllers bind requests, read the authenticated HTTP principal, obtain CSRF tokens, call services and choose HTTP responses. They contain no database queries or use-case rules.
- Application/Service contains AuthService and DashboardService. Application/Interfaces defines their DI contracts and the narrow interfaces they use for Identity, dashboard persistence and readiness.
- Domain/DTOs contains ordinary classes with public properties for request/response data and dashboard query criteria. Domain/Matters retains independent entities and enums. All handwritten backend classes use ordinary constructors, without sealed classes or records.
- Infrastructure implements Identity/cookie operations and database queries, and owns EF configuration, migrations, initialization, hosting configuration, middleware and OpenAPI. Program calls WorkspaceHosting to register dependencies, initialize when requested, and configure the pipeline.

## Responsibilities and tradeoffs

AuthService validates login input, trims the email and specifies that the required role is Admin. The Identity adapter checks that role before issuing a cookie and delegates password hashing, lockout and session revocation to ASP.NET Identity. It must not implement custom password cryptography.

DashboardService chooses the UTC date, seven-day exclusive upper bound, closed-status exclusion and row limits. DashboardReader translates these criteria into SQL. Counts and rows remain in one repeatable-read transaction; moving query policy to Application does not require loading every matter into memory.

LoginRequest uses standard DataAnnotations so MVC returns the existing validation ProblemDetails response and AuthService can validate calls made outside HTTP. Model construction safeguards (text limits, enum values, valid deadlines and UTC normalization) remain in Domain. These are data invariants, not controller logic. Database constraints provide the final integrity boundary.

AdminUser remains in Infrastructure because it inherits the framework's IdentityUser type. Moving it into Domain would introduce an Identity dependency. Client and Matter remain domain models.

Hosting configuration belongs to Infrastructure at the user's request. This makes Infrastructure depend on ASP.NET and Swagger, but keeps Application and Domain independent of those frameworks. Swagger's package reference moved from API to Infrastructure without changing its version. API keeps EF design tooling for migration commands.

Plain mutable DTO classes are easy to inspect and explain. They do not provide record value equality, and response data can be changed after construction. Persistence entities still protect their setters, and HTTP contracts remain unchanged. No generic repository or extra framework was introduced.

## Compatibility and verification

Routes, JSON field names, cookie settings, CSRF enforcement, authorization, rate limiting, migration IDs, database mappings and seed behavior are preserved. No new migration is required. Existing databases need only the updated application.

Application unit tests cover invalid login input, email normalization without changing passwords, the Admin role requirement, logout validation, UTC date selection, dashboard limits and cancellation propagation. PostgreSQL/HTTP tests cover fresh migration, repeated seeding, authentication and cross-session logout, CSRF, role denial, Swagger, database constraints and date boundaries.
## Applying the layout to client records

ClientsController delegates to ClientService through constructor injection. The service uses the same Client name rule for creation and renaming. ClientStore owns the EF query and write operations. Each save updates one client and commits atomically. Matters reference the stable client ID, so renaming requires a single row update. The Compose runtime role receives insert access to the client ID and name and update access to the name through the initializer.
