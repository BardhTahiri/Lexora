# Shared API response classes

Client and matter write services return `SuccessfulResponse` or `ErrorResponse`, both inheriting the small `ApiResponse` base class in Domain/ApiResponse. For example, a saved matter returns `new SuccessfulResponse(matter.Id, 201)`; a missing client returns `new ErrorResponse("The requested record was not found.", 404)`.

These are plain objects, not services. Application has no ASP.NET dependency. Infrastructure's `ToActionResult` extension converts them to MVC results. Controllers only delegate and map. Validation and business rules remain in Application; unexpected database failures still reach the existing exception handler.

Success bodies remain the existing DTO or ID, updates return 204 with no body, and errors remain ProblemDetails (ValidationProblemDetails for 400). This avoids a frontend contract change. Auth and reads retain their existing typed contracts in this small refactor.

Swagger response declarations live together in `ResponseConvention`, rather than on each controller action. A new endpoint must update that convention; integration tests check the documented schemas/statuses. The trade-off is that the shared payload uses `object` and does not enforce its type at compile time. Concrete DTOs and endpoint contract tests cover the HTTP boundary. No schema migration is required.
