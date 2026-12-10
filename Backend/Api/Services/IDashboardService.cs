using Api.DTOs.Dashboard;

namespace Api.Services;

public interface IDashboardService
{
    Task<DashboardCountsDto> GetCountsAsync(CurrentUser currentUser, CancellationToken cancellationToken);
}