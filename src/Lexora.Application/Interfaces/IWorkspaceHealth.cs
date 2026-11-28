namespace Lexora.Application.Interfaces;

public interface IWorkspaceHealth
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
