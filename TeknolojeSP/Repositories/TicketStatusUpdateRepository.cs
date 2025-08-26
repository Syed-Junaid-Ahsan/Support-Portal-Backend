using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.TicketHistoryDTO;
using TeknolojeSP.DTOs.TicketStatusUpdateDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface ITicketStatusUpdateRepository
    {  
        Task<Ticket> GetTicketByIdAsync(int TicketId);
        Task<string> GetProjectNameByIdAsync(int TicketId);
        Task<List<TicketStatusUpdateUserIdDTO>> GetUserIdAndRoleByTicketIdAsync(int id);

        Task<List<TicketHistory>> GetAllTicketHistoryByIdAsync(int TicketId);

        Task<string> GetFromUserNameByUserId(int UserId);

        Task<string> GetRollNameByIdAsync(int loggedInUserId);
        Task<string> GetTicketStatusByIdAsync(int TicketId);
    }

    public class TicketStatusUpdateRepository : ITicketStatusUpdateRepository
    {
        private readonly AppDbContext _context;
        public TicketStatusUpdateRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Ticket> GetTicketByIdAsync(int TicketId) 
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == TicketId);
            return ticket;
        }

        public async Task<string> GetProjectNameByIdAsync(int TicketId)
        {
            return await _context.Tickets
                .Where(t => t.Id == TicketId)
                .Select(t => t.Project.Name)
                .FirstOrDefaultAsync() ?? string.Empty;
        }
        public async Task<List<TicketStatusUpdateUserIdDTO>> GetUserIdAndRoleByTicketIdAsync(int id)
        {
            int projectId = await _context.Tickets.Where(ticket => ticket.Id == id).Select(x => x.ProjectId).FirstOrDefaultAsync();

            // Step 1: Get all group IDs for the project
            int groupId = await _context.Groups
                .Where(g => g.ProjectId == projectId)
                .Select(g => g.Id)
                .FirstOrDefaultAsync();

            // Step 2: Get all client IDs for the project
            List<int> clientIds = await _context.Groups
                      .Where(g => g.ProjectId == projectId)
                      .SelectMany(g => g.Clients)
                      .Select(c => c.UserId)
                      .Distinct()
                      .ToListAsync();

            if (groupId <= 0 )
                return new List<TicketStatusUpdateUserIdDTO>();

            // Step 3: Get user IDs from Resources
            List<int> resourceUserIds = await _context.Resources
                .Where(r => r.GroupId == groupId)
                .Select(r => r.UserId)
                .Distinct()
                .ToListAsync();

            if (!resourceUserIds.Any() && !clientIds.Any())
                return new List<TicketStatusUpdateUserIdDTO>();

            // Step 4: Merge clientIds into userIds
            List<int> allUserIds = resourceUserIds
                .Concat(clientIds)
                .Distinct()
                .ToList();

            // Step 5: Fetch user data
            var result = await _context.Users
                .Where(u => allUserIds.Contains(u.Id) && u.DeletedAt == null)
                .Include(u => u.Role)
                .Select(u => new TicketStatusUpdateUserIdDTO
                {
                    UserId = u.Id,
                    UserName = u.FirstName + " " + u.LastName,
                    RoleName = u.Role != null ? u.Role.Name : "Unknown",
                    Email = u.Email
                })
                .ToListAsync();

            return result;

        }

        public async Task<string> GetFromUserNameByUserId(int UserId)
        {
            return await _context.Users.Where(x => x.Id == UserId).Select(x => x.FirstName + " " + x.LastName).FirstOrDefaultAsync();
        }

        public async Task<List<TicketHistory>> GetAllTicketHistoryByIdAsync(int TicketId) 
        {
            return await _context.TicketHistories.Where(x => x.TicketId == TicketId).ToListAsync();
        }

        public async Task<string> GetRollNameByIdAsync(int loggedInUserId)
        {
          return  await _context.Users.Where(x => x.Id == loggedInUserId)
                  .Select(x => x.Role.Name)
                  .FirstOrDefaultAsync();
        }

        public async Task<string> GetTicketStatusByIdAsync(int TicketId) 
        {
          return await _context.Tickets
                .Where(x => x.Id == TicketId)
                .Select(x => x.Status)
                .FirstOrDefaultAsync();
        }
    }
}
