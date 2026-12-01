using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IAdminNotificationStore
{
    Task<AdminNotificationPage> ListAsync(int offset, Guid? matterId, CancellationToken ct);
    Task<bool> MarkReadAsync(Guid id, DateTimeOffset now, CancellationToken ct);
}
