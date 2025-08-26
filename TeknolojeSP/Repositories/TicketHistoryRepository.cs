using System.Linq;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.TicketHistoryDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface ITicketHistoryRepository
    {
        Task<List<TicketHistoryRoleUserDTO>>  GetRoleByProject(int projectId);
        Task<List<TicketHistoryRoleUserDTO>>  GetClientByProject(int projectId);
        Task<TicketHistoryRoleUserDTO> GetUserNameAndRoleNameById(int userId);
        Task CreateTicketHistoryAsync(List<TicketHistory> ticketHistory);
        Task<(string SubmittedBy, DateTimeOffset SubmittedDate, DateTimeOffset LastUpdated)> GetTicketHistoryDetailAsync(int ticketId);
        Task<List<TicketHistoryDetailTimeLineDTO>> GetTicketHistoryTimelLineAsync(int ticketId);
    }

    public class TicketHistoryRepository : ITicketHistoryRepository
    {
        private readonly AppDbContext _context;

        public TicketHistoryRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<TicketHistoryRoleUserDTO>> GetRoleByProject(int projectId)
        {
            var groupIds = await _context.Groups
                          .Where(x => x.ProjectId == projectId)
                          .Select(g => g.Id)
                          .ToListAsync();

            if (!groupIds.Any())
                return new List<TicketHistoryRoleUserDTO>();

            var userIds = await _context.Resources
                         .Where(r => groupIds.Contains(r.GroupId))
                         .Select(r => r.UserId)
                         .Distinct()
                         .ToListAsync();

            return await _context.Users
                   .Where(u => userIds.Contains(u.Id) && u.DeletedAt == null)
                   .Include(u => u.Role)
                   .Select(u => new TicketHistoryRoleUserDTO
                   {
                       UserId  = u.Id,
                       UserName = u.FirstName + " " + u.LastName,
                       RoleName = u.Role != null ? u.Role.Name : "Unknown",
                       Email = u.Email
                   })
                   .ToListAsync();       
        }

       public async Task<List<TicketHistoryRoleUserDTO>> GetClientByProject(int projectId) 
       {
            var groupIds = await _context.Groups
                         .Where(x => x.ProjectId == projectId)
                         .Select(g => g.Id)
                         .ToListAsync();

            var userIds =  await _context.Clients.Where(x => groupIds.Contains(x.GroupId)).Select(x=>x.UserId).ToListAsync();

            return await _context.Users
              .Where(u => userIds.Contains(u.Id) && u.DeletedAt == null)
              .Include(u => u.Role)
              .Select(u => new TicketHistoryRoleUserDTO
              {
                  UserId = u.Id,
                  UserName = u.FirstName + " " + u.LastName,
                  RoleName = u.Role != null ? u.Role.Name : "Unknown"
              })
              .ToListAsync();
        }

        public async Task<TicketHistoryRoleUserDTO> GetUserNameAndRoleNameById(int userId)
        {
            return (await _context.Users
                .Where(u => u.Id == userId && u.DeletedAt == null)
                .Include(u => u.Role)
                .Select(u => new TicketHistoryRoleUserDTO
                {
                    UserName = u.FirstName + " " + u.LastName,
                    RoleName = u.Role != null ? u.Role.Name : "Unknown"
                })
                .FirstOrDefaultAsync())!;
        }

        public async Task CreateTicketHistoryAsync(List<TicketHistory> ticketHistory)
        {
            await _context.TicketHistories.AddRangeAsync(ticketHistory);
            await _context.SaveChangesAsync();
        }

        public async Task<(string SubmittedBy, DateTimeOffset SubmittedDate, DateTimeOffset LastUpdated)> GetTicketHistoryDetailAsync(int ticketId)
        {         
            var ticketData = await _context.Tickets
                .Where(t => t.Id == ticketId)
                .Select(t => new
                {
                    SubmittedBy = t.TicketSubmittedByNavigation.FirstName + " " + t.TicketSubmittedByNavigation.LastName,
                    SubmittedDate = t.TicketSubmittedByNavigation.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (ticketData == null)
                throw new Exception("Ticket not found");

            var lastUpdated = await _context.TicketHistories
                .Where(th => th.TicketId == ticketId)
                .OrderByDescending(th => th.ChangedDate)
                .Select(th => th.ChangedDate)
                .FirstOrDefaultAsync();

            return (ticketData.SubmittedBy, ticketData.SubmittedDate, lastUpdated);
        }

        public async Task<List<TicketHistoryDetailTimeLineDTO>> GetTicketHistoryTimelLineAsync(int ticketId) 
        {
           var TicketHistory =  await _context.TicketHistories.Where(x => x.TicketId == ticketId).ToListAsync();

            return TicketHistory.Select(x => new TicketHistoryDetailTimeLineDTO
            {
                Action = x.Action,
                ActionDetail = x.ActionDetail,
                UpdatedDate = x.ChangedDate
            }).ToList();
        }
    }
}
