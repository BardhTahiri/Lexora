using Lexora.Domain.DTOs;
namespace Lexora.Application.Interfaces;
public interface IDashboardService
{
    Task<WorkspaceDashboard> GetAsync(CancellationToken cancellationToken);
}
