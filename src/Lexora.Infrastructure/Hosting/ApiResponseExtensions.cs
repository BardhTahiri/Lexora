using Lexora.Domain.ApiResponse;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Infrastructure.Hosting;

public static class ApiResponseExtensions
{
    public static IActionResult ToActionResult(this ApiResponse response)
    {
        if (response is SuccessfulResponse success)
        {
            if (success.Data is Lexora.Domain.DTOs.PdfContent pdf)
                return new FileContentResult(pdf.Bytes, "application/pdf") { FileDownloadName = pdf.DownloadName, EnableRangeProcessing = true };
            if (success.StatusCode == 204) return new NoContentResult();
            return new ObjectResult(success.Data) { StatusCode = success.StatusCode };
        }

        if (response is ErrorResponse error)
        {
            ProblemDetails problem = error.StatusCode == 400
                ? new ValidationProblemDetails(new Dictionary<string, string[]> { [""] = [error.Message] })
                    { Title = "One or more validation errors occurred." }
                : new ProblemDetails { Title = error.Message };
            problem.Status = error.StatusCode;
            return new ObjectResult(problem) { StatusCode = error.StatusCode };
        }

        throw new InvalidOperationException("Unknown API response type.");
    }
}
