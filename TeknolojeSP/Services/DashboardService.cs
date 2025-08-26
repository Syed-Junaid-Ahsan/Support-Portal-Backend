using Microsoft.AspNetCore.Http;
using TeknolojeSP.DTOs.DashboardDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface IDashboardService
    {
        Task<FullDashboardDTO?> GetFullDashboardData();
    }
    public class DashboardService : IDashboardService
    {
        private readonly IDashboardRepository _dashboardRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public DashboardService(IDashboardRepository dashboardRepository, IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            _dashboardRepository = dashboardRepository;
        }

        public async Task<FullDashboardDTO?> GetFullDashboardData()
        {
            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

            if (!int.TryParse(userIdString, out int userId))
                return null;

            string? userRoleName = await _dashboardRepository.GetUserRoleNameAsync(userId);
            if (string.IsNullOrWhiteSpace(userRoleName))
                return null;

            var inProgressTickets = await _dashboardRepository.GetAllTicketAsync(userId);

            var now = DateTimeOffset.UtcNow;
            var last3Days = now.AddDays(-3);
            var last7Days = now.AddDays(-7);
            var last30Days = now.AddDays(-30);

            var last3DaysData = await _dashboardRepository.GetDeveloperQAClientTicketsAsync(userId, last3Days, userRoleName);
            var last7DaysData = await _dashboardRepository.GetDeveloperQAClientTicketsAsync(userId, last7Days, userRoleName);
            var last30DaysData = await _dashboardRepository.GetDeveloperQAClientTicketsAsync(userId, last30Days, userRoleName);

            var chartData = new DashboardCounterWrapperDTO
            {
                Last3Days = last3DaysData,
                Last7Days = last7DaysData,
                Last30Days = last30DaysData
            };

            var counterData = await _dashboardRepository.GetDashboardCounter(userId, userRoleName);

            return new FullDashboardDTO
            {
                InProgressTickets = inProgressTickets ?? new(),
                ChartData = chartData,
                CounterData = counterData
            };
        }

    }
}
