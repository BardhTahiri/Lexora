using Lexora.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class WorkspaceHealth : IWorkspaceHealth
{
    private readonly WorkspaceDb db;

    public WorkspaceHealth(WorkspaceDb db)
    {
        this.db = db;
    }

    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            // An empty but reachable database must not report ready before migration.
            await db.Matters.AnyAsync(cancellationToken);
            return true;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
