using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.DashboardDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface IDashboardRepository
    {
        Task<List<DashboardReadDTO>> GetAllTicketAsync(int userId);
        Task<DashboardChartDTO> GetDeveloperQAClientTicketsAsync(int userId, DateTimeOffset fromDate, string UserRole);
        Task<DashboardCounterDTO> GetDashboardCounter(int userId, string userRoleName);
        Task<string> GetUserRoleNameAsync(int UserId);
    }
    public class DashboardRepository : IDashboardRepository
    {
        private readonly AppDbContext _context;

        public DashboardRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<DashboardReadDTO>> GetAllTicketAsync(int userId)
        {
             List<int> ticketIds = await _context.TicketHistories.Where(x => x.ToUserId == userId && x.FromUserId == userId && x.IsActive).Select(TI=>TI.TicketId).ToListAsync();

             return await _context.Tickets.Where(x => ticketIds.Contains(x.Id) && x.Status != "Closed").Select(i => new DashboardReadDTO
             { 
               TicketId = i.Id,
               ProjectName = i.Project.Name,
               TicketStatus = i.Status,
               TicketPriority = i.Priority,
               TicketDescription = i.Description,
               TicketSubmittedBy = i.TicketSubmittedByNavigation.FirstName + " " + i.TicketSubmittedByNavigation.LastName,
               StuckTime = EF.Functions.DateDiffMinute(i.TicketHistories.OrderByDescending(th => th.ChangedDate).Select(th => th.ChangedDate).FirstOrDefault(), DateTimeOffset.UtcNow),
               workingHours = i.WorkingHours,
             }).ToListAsync();               
        }

        public async Task<DashboardChartDTO> GetDeveloperQAClientTicketsAsync(int userId, DateTimeOffset fromDate, string UserRoleName) 
        {

            List<int> ticketIds;
            if (UserRoleName == "CLIENT")
            {
                 List<int> totalTicket = await _context.Tickets.Where(x => x.TicketSubmittedBy == userId).Select(TI => TI.Id).ToListAsync();

                 ticketIds = await _context.TicketHistories.Where(x => totalTicket.Contains(x.TicketId) && x.ChangedDate >= fromDate).Select(Ti => Ti.TicketId).ToListAsync();
            }
            else {
                 ticketIds = await _context.TicketHistories
                          .Where(x => x.ToUserId == userId && x.FromUserId != userId && x.ChangedDate >= fromDate)
                          .Select(t => t.TicketId)
                          .Distinct()
                          .ToListAsync();
            }   

            int totalTickets = await _context.Tickets
                .CountAsync(x => ticketIds.Contains(x.Id));

            List<int> CompleteticketIds = await _context.TicketHistories
                        .Where(x => x.ToUserId == userId && x.FromUserId == userId && x.IsActive)
                        .Select(t => t.TicketId)
                        .Distinct()
                        .ToListAsync();

            int completedTickets = await _context.Tickets
                .CountAsync(x => CompleteticketIds.Contains(x.Id) && x.Status == "Closed");
            
            int pendingTickets = await _context.Tickets.CountAsync(x => ticketIds.Contains(x.Id) && x.Status != "Closed");

            //int reopenTicketCount = await _context.TicketHistories
            //                       .Where(th => ticketIds.Contains(th.TicketId) && th.CurentlyAt == "ReOpen")
            //                       .CountAsync();

            return new DashboardChartDTO
            {
                TotalTickets = totalTickets,
                CompletedTickets = completedTickets,
                PendingTicket = pendingTickets
            };
        }

        public async Task<DashboardCounterDTO> GetDashboardCounter(int userId, string userRoleName) 
        {
            List<int> ticketIds;
            if (userRoleName == "CLIENT")
            {
                ticketIds = await _context.Tickets.Where(x => x.TicketSubmittedBy == userId).Select(TI => TI.Id).ToListAsync();
            }
            else
            {
                ticketIds = await _context.TicketHistories
                         .Where(x => x.ToUserId == userId && x.FromUserId != userId)
                         .Select(t => t.TicketId)
                         .Distinct()
                         .ToListAsync();
            }

            int totalTickets = await _context.Tickets
                .CountAsync(x => ticketIds.Contains(x.Id));

           List<int> CompleteticketIds = await _context.TicketHistories
                        .Where(x => x.ToUserId == userId && x.FromUserId == userId && x.IsActive)
                        .Select(t => t.TicketId)
                        .Distinct()
                        .ToListAsync();

            int completedTickets = await _context.Tickets
                .CountAsync(x => CompleteticketIds.Contains(x.Id) && x.Status == "Closed");

            int pendingTickets = await _context.Tickets.CountAsync(x => ticketIds.Contains(x.Id) && x.Status != "Closed");

            List<int> reopenTicketUserIds = await _context.TicketHistories
                                    .Where(th => ticketIds.Contains(th.TicketId) && th.Action == "ReOpened").Select(x => x.FromUserId)
                                    .ToListAsync();

           int reopenTicketCount = await _context.Users.Where(x => reopenTicketUserIds.Contains(x.Id) && x.Role.Name == "CLIENT").CountAsync();

            return new DashboardCounterDTO
            {
                TotalTickets = totalTickets,
                CompletedTickets = completedTickets,
                PendingTicket = pendingTickets,
                ReOpenTicket = reopenTicketCount
            };

        }

        public async Task<string> GetUserRoleNameAsync(int UserId) 
        {
          return await _context.Users.Where(x=>x.Id == UserId && x.DeletedAt == null).Select(r=>r.Role.Name).FirstOrDefaultAsync();
        }

    }
}
