using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;

namespace Lexora.Application.Service;

public class AdminNotificationService(IAdminNotificationStore store, TimeProvider clock)
{
    public async Task<ApiResponse> ListAsync(int page, Guid? matterId, CancellationToken ct)
    {
        if (page is < 1 or > 85000000) return new ErrorResponse("Invalid page.");
        return new SuccessfulResponse(await store.ListAsync((page - 1) * 25, matterId, ct));
    }

    public async Task<ApiResponse> MarkReadAsync(Guid id, CancellationToken ct) =>
        await store.MarkReadAsync(id, clock.GetUtcNow(), ct)
            ? new SuccessfulResponse(statusCode: 204) : new ErrorResponse("Notification unavailable.", 404);
}
