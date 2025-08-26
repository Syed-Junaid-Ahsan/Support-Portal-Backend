using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{

    public interface IAdminDashboardRepository
    {
        Task<VwAdminDashboardSummary> GetAllViewDataAsync();
        Task<string> GetTicketCodeAsync(int? id);
        Task<List<TeknolojeSP.Models.Group>> GetAllGroupsAsync();
        Task<List<VwAdminDashboardSummary>> GetDashboardByGroupAsync(int id);
    }

    public class AdminDashboardRepository : IAdminDashboardRepository
    {
        private readonly AppDbContext _context;

        public AdminDashboardRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<VwAdminDashboardSummary> GetAllViewDataAsync()
        {
            var data = await _context.VwAdminDashboardSummaries
                      .Where(x => x.PeriodName == "All Time")
                      .ToListAsync(); 

            var longestTicketEntry = data
                .OrderByDescending(x =>
                {
                    if (TimeSpan.TryParseExact(x.LongestTicketTimeHhmmss, @"h\:mm\:ss", null, out var ts))
                        return ts;
                    return TimeSpan.Zero;
                })
                //.OrderByDescending(x => TimeSpan.Parse(x.LongestTicketTimeHhmmss))
                .FirstOrDefault();

            return longestTicketEntry;
        }

        public async Task<List<TeknolojeSP.Models.Group>> GetAllGroupsAsync()
        {
            return await _context.Groups.ToListAsync();
        }
        public async Task<string> GetTicketCodeAsync(int? id) 
        {
           return await _context.Tickets.Where(x => x.Id == id).Select(x => x.TicketCode).FirstOrDefaultAsync();
        }
        public async Task<List<VwAdminDashboardSummary>> GetDashboardByGroupAsync(int id) 
        {
            return await _context.VwAdminDashboardSummaries.Where(x=>x.GroupId == id).ToListAsync();
        }
    }
}
