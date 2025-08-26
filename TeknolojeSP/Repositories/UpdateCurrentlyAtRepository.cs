using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.TicketDTO;
using TeknolojeSP.DTOs.TicketStatusUpdateDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface IUpdateCurrentlyAtRepository
    {
        Task<List<TicketHistory>> GetAllTicketHistoryByIdAsync(int ticketId);

        Task<TicketStatusUpdateUserIdDTO> GetuserNameAndRollByIdAsync(int UserId);

    }

    public class UpdateCurrentlyAtRepository : IUpdateCurrentlyAtRepository
    {
        private readonly AppDbContext _context;
        public UpdateCurrentlyAtRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<TicketHistory>> GetAllTicketHistoryByIdAsync(int ticketId) 
        {
            return await _context.TicketHistories.Where(x => x.TicketId == ticketId).OrderByDescending(c => c.ChangedDate).ToListAsync();
        }
        public async Task<TicketStatusUpdateUserIdDTO> GetuserNameAndRollByIdAsync(int UserId) 
        {
         return await  _context.Users.Where(x => x.Id == UserId && x.DeletedAt == null).Select(u => new TicketStatusUpdateUserIdDTO
                {
                   UserId = u.Id,
                   UserName = u.FirstName + " " + u.LastName,
                   RoleName = u.Role != null ? u.Role.Name : "Unknown"
                }).FirstOrDefaultAsync();
        }

    }
}
