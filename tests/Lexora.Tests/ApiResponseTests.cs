using Lexora.Domain.ApiResponse;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Lexora.Tests;

public class ApiResponseTests
{
    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    public void Successful_response_preserves_status_and_payload(int status)
    {
        var payload = new { Id = Guid.NewGuid() };
        var result = Assert.IsType<ObjectResult>(new SuccessfulResponse(payload, status).ToActionResult());
        Assert.Equal(status, result.StatusCode);
        Assert.Same(payload, result.Value);
    }

    [Fact]
    public void No_content_has_no_body()
    {
        Assert.IsType<NoContentResult>(new SuccessfulResponse(statusCode: 204).ToActionResult());
        Assert.Throws<ArgumentException>(() => new SuccessfulResponse("unexpected body", 204));
    }

    [Fact]
    public void Validation_errors_keep_the_existing_frontend_contract()
    {
        var result = Assert.IsType<ObjectResult>(new ErrorResponse("Invalid deadline.").ToActionResult());
        Assert.Equal(400, result.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(result.Value);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Invalid deadline.", Assert.Single(problem.Errors[""]));
    }

    [Fact]
    public void Missing_records_return_problem_details()
    {
        var result = Assert.IsType<ObjectResult>(new ErrorResponse("Record not found.", 404).ToActionResult());
        Assert.Equal(404, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Record not found.", problem.Title);
    }
}
