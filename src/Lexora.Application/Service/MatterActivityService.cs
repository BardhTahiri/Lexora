using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;

namespace Lexora.Application.Service;

public class MatterActivityService(IMatterActivityStore store)
{
    public async Task<ApiResponse> ListAsync(Guid matterId, int page, CancellationToken ct)
    {
        if (page is < 1 or > 85000000) return new ErrorResponse("Invalid page.");
        var result = await store.ListAsync(matterId, (page - 1) * 25, ct);
        return result is null ? new ErrorResponse("Matter unavailable.", 404) : new SuccessfulResponse(result);
    }
}
