using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class AdminNotificationStore(WorkspaceDb db) : IAdminNotificationStore
{
    public async Task<AdminNotificationPage> ListAsync(int offset, Guid? matterId, CancellationToken ct)
    {
        var query = from notice in db.AdminNotifications.AsNoTracking()
                    join matter in db.Matters.AsNoTracking() on notice.MatterId equals matter.Id
                    where matter.ArchivedAt == null && (matterId == null || matter.Id == matterId)
                    select new AdminNotificationDetails
                    {
                        Id = notice.Id, MatterId = matter.Id, MatterTitle = matter.Title,
                        Kind = notice.Kind, CreatedAt = notice.CreatedAt, ReadAt = notice.ReadAt
                    };
        var unread = await query.CountAsync(n => n.ReadAt == null, ct);
        var items = await query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip(offset).Take(26).ToListAsync(ct);
        return new AdminNotificationPage { Items = items.Take(25).ToList(), UnreadCount = unread, HasNext = items.Count > 25 };
    }

    public async Task<bool> MarkReadAsync(Guid id, DateTimeOffset now, CancellationToken ct) =>
        await db.AdminNotifications.Where(n => n.Id == id &&
                db.Matters.Any(m => m.Id == n.MatterId && m.ArchivedAt == null))
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.ReadAt, n => n.ReadAt ?? now), ct) == 1;
}
