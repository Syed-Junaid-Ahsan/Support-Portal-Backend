using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Formatters.Xml;
using TeknolojeSP.DTOs.AdminDashboardDTO;
using TeknolojeSP.DTOs.CommentDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{

    public interface IAdminDashboardService
    {
       Task<AdminDashboardDTO> GetAllDashboard();
       Task<AdminDashboardWrapperDTO> GetAdminDashboardByGroup(int id);
    }

    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IAdminDashboardRepository _adminDashboardRepository;

        public AdminDashboardService(IAdminDashboardRepository adminDashboardRepository)
        {
            _adminDashboardRepository = adminDashboardRepository;
        }

        public async Task<AdminDashboardDTO> GetAllDashboard()
        {

            VwAdminDashboardSummary AllData = await _adminDashboardRepository.GetAllViewDataAsync();

            List<TeknolojeSP.Models.Group> Groups = await _adminDashboardRepository.GetAllGroupsAsync(); 

            if (AllData == null || string.IsNullOrEmpty(AllData.PeriodName))
                return null;

            if (Groups == null || Groups.Count <= 0)
                return null;

            string ticketCode = await _adminDashboardRepository.GetTicketCodeAsync(AllData.LongestTimeTicketId);

           return new AdminDashboardDTO
                  {
                      groupName = AllData.GroupName,
                      ticketCode = ticketCode,
                      totalTickets = AllData.TotalTickets,
                      avgCompletionTimeHhmmss = AllData.AvgCompletionTimeHhmmss,
                      longestTicketTimeHhmmss = AllData.LongestTicketTimeHhmmss,
                      reopenedCount = AllData.ReopenedCount,
                      pendingTickets = AllData.PendingTickets,
                      Groups = Groups.Select(g => new GroupList
                      {
                          id = g.Id,    
                          name = g.Name  
                      }).ToList()
           };         
        }

        public async Task<AdminDashboardWrapperDTO> GetAdminDashboardByGroup(int id)
        {
            var groupData = await _adminDashboardRepository.GetDashboardByGroupAsync(id);

            if (groupData == null || groupData.Count <= 0)
                return null;

            var dataByPeriod = groupData.ToDictionary(g => g.PeriodName, StringComparer.OrdinalIgnoreCase);

            async Task<GroupDashboardDTO> MapAsync(string periodName)
            {
                if (dataByPeriod.TryGetValue(periodName, out var data) && data != null)
                {
                    string ticketCode = await _adminDashboardRepository.GetTicketCodeAsync(data.LongestTimeTicketId);

                    return new GroupDashboardDTO
                    {
                        groupId = data.GroupId,
                        groupName = data.GroupName,
                        totalTickets = data.TotalTickets,
                        avgCompletionTimeHhmmss = data.AvgCompletionTimeHhmmss,
                        longestTicketTimeHhmmss = data.LongestTicketTimeHhmmss,
                        reopenedCount = data.ReopenedCount,
                        pendingTickets = data.PendingTickets,
                        ticketCode = ticketCode
                    };
                }
                return null;
            }

            var allTimeData = await MapAsync("All Time");
            var last7Days = await MapAsync("7 Days");
            var last30Days = await MapAsync("1 Month");
            var last1Years = await MapAsync("1 Year");

            return new AdminDashboardWrapperDTO
            {
                allData = allTimeData,
                last7Days = last7Days,
                last30Days = last30Days,
                last1Years = last1Years
            };
        }
    }
}
