using Lexora.Domain.DTOs;
namespace Lexora.Application.Interfaces;
public interface IDashboardStore
{
    Task<WorkspaceDashboard> ReadAsync(DashboardQuery query, CancellationToken cancellationToken);
}
