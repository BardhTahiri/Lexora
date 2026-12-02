using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class MatterActivityStore(WorkspaceDb db) : IMatterActivityStore
{
    public async Task<MatterActivityPage?> ListAsync(Guid matterId, int offset, CancellationToken ct)
    {
        var matter = await db.Matters.AsNoTracking().Where(m => m.Id == matterId && m.ArchivedAt == null)
            .Select(m => new
            {
                Items = db.MatterActivities.Where(a => a.MatterId == m.Id)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Skip(offset).Take(26).Select(a => new MatterActivityDetails
                    {
                        Id = a.Id, Kind = a.Kind, CreatedAt = a.CreatedAt, Label = a.Label
                    }).ToList()
            }).SingleOrDefaultAsync(ct);
        if (matter is null) return null;
        return new MatterActivityPage { Items = matter.Items.Take(25).ToList(), HasNext = matter.Items.Count > 25 };
    }
}
