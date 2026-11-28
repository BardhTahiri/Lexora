using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class MatterStore : IMatterStore
{
    private readonly WorkspaceDb db;

    public MatterStore(WorkspaceDb db)
    {
        this.db = db;
    }

    public async Task AddAsync(Matter matter, CancellationToken ct)
    {
        db.Matters.Add(matter);
        await db.SaveChangesAsync(ct);
    }

    public Task<Matter?> FindAsync(Guid id, CancellationToken ct) =>
        db.Matters.SingleOrDefaultAsync(m => m.Id == id, ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
