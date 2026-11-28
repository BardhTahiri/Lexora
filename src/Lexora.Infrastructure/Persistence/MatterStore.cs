using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;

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
}
