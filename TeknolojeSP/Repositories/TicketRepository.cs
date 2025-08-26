using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.TciketDetailDTO;
using TeknolojeSP.DTOs.TicketDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface ITicketRepository
    {
        Task<List<Ticket>> GetAllTicketAsync(int userId);
        Task CreateTicketAsync(Ticket ticket);
        Task CreateTicketAttachmentAsync(TicketAttachment ticketAtchment);
        Task<Ticket> GetTicketByIdAsync(int id);
        Task<List<TicketAttachment>> GetAttachmentsByIdsAsync(List<int> ids);
        Task<List<TicketAttachment>> GetAttachmentsByTicketIdAsync(int Id);
        Task DeleteTicketAttachmentAsync(int id);
        Task<Ticket> GetDeleteTicketsByIdsAsync(int id);
        Task<bool> DeleteTicketAsync(int ticketId);
        Task<List<Project>> GetProjectNameByUserId(int UserId);
        Task<string> GetProjectNameByPorjectId(int ProjectId);
        Task<string> GetUserNameByUserId(int UserId);
        Task<List<string>> GetTicketNumberByUserId(int UserId);
        Task<List<int>> GetResourceOwnerByTicketIdAsync(int Id);

    }

    public class TicketRepository : ITicketRepository
    {
        private readonly AppDbContext _context;
        public TicketRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<List<Ticket>> GetAllTicketAsync(int userId)
        {
            bool exist = _context.ResourceOwners.Any(x => x.UserId == userId);

            List<int>  ticketIds = await _context.TicketHistories.Where(x => x.ToUserId == userId && (x.IsActive == true || exist)).Select(x => x.TicketId).Distinct().ToListAsync(); 

            var allTickets = await _context.Tickets
                .Where(t => ticketIds.Contains(t.Id))
                .Include(t => t.Project)
                .Include(th => th.TicketHistories)
                .Include(t => t.TicketAttachments)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            return allTickets;
        }

        public async Task<List<TicketAttachment>> GetAttachmentsByIdsAsync(List<int> ids)
        {
            return await _context.TicketAttachments
                .Where(a => ids.Contains(a.Id))
                .ToListAsync();
        }

        public async Task CreateTicketAsync(Ticket ticket)
        {
            await _context.Tickets.AddAsync(ticket);
            await _context.SaveChangesAsync();
        }

        public async Task CreateTicketAttachmentAsync(TicketAttachment ticketAtchment)
        {
            await _context.TicketAttachments.AddAsync(ticketAtchment);
            await _context.SaveChangesAsync();
        }

        public async Task<Ticket> GetTicketByIdAsync(int id)
        {
            return await _context.Tickets.Include(x => x.Project).Include(x => x.TicketAttachments)
                 .Include(x => x.TicketHistories)
                 .Include(x => x.TicketSubmittedByNavigation)
                 .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<List<TicketAttachment>> GetAttachmentsByTicketIdAsync(int Id)
        {
            return await _context.TicketAttachments
                        .Where(x => x.TicketId == Id)
                        .ToListAsync();
        }

        public async Task DeleteTicketAttachmentAsync(int id)
        {
            var entity = await _context.TicketAttachments.FindAsync(id);
            if (entity != null)
            {
                _context.TicketAttachments.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Ticket> GetDeleteTicketsByIdsAsync(int id)
        {
            return await _context.Tickets.Include(x => x.TicketHistories).FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<bool> DeleteTicketAsync(int ticketId)
        {

            var ticket = await _context.Tickets
                .Include(t => t.TicketAttachments)
                .Include(t => t.TicketHistories)
                .Include(t => t.Comments).ThenInclude(c => c.CommentAttachments)
                .FirstOrDefaultAsync(t => t.Id == ticketId);

            if (ticket == null)
                return false;

            var allCommentAttachments = ticket.Comments.SelectMany(c => c.CommentAttachments);
            _context.CommentAttachments.RemoveRange(allCommentAttachments);

            if (ticket.Comments.Any())
            {
                _context.Comments.RemoveRange(ticket.Comments);
            }

            if (ticket.TicketHistories.Any())
            {
                _context.TicketHistories.RemoveRange(ticket.TicketHistories);
            }

            if (ticket.TicketAttachments.Any())
            {
                _context.TicketAttachments.RemoveRange(ticket.TicketAttachments);
            }

            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<Project>> GetProjectNameByUserId(int UserId)
        {
            return await _context.Clients
                .Where(c => c.UserId == UserId)
                .Select(c => c.Group.Project)
                .Distinct()
                .ToListAsync();
            // return await _context.Groups.Where(x => x.ClientId == UserId).Select(x => x.Project).ToListAsync();
        }

        public async Task<string> GetProjectNameByPorjectId(int ProjectId)
        {
            return await _context.Projects.Where(x => x.Id == ProjectId).Select(x => x.Name).FirstOrDefaultAsync();
        }

        public async Task<string> GetUserNameByUserId(int UserId)
        {
            return await _context.Users
                        .Where(x => x.Id == UserId)
                        .Select(x => x.FirstName + " " + x.LastName)
                        .FirstOrDefaultAsync();
        }

        public async Task<List<string>> GetTicketNumberByUserId(int UserId)
        {
            return await _context.Tickets.Where(x => x.TicketSubmittedBy == UserId)
                  .Select(x => x.TicketCode).ToListAsync();
        }

        public async Task<List<int>> GetResourceOwnerByTicketIdAsync(int Id)
        {
            int projectId = await _context.Tickets.Where(ticket => ticket.Id == Id).Select(x => x.ProjectId).FirstOrDefaultAsync();

            int GroupId = await _context.Groups.Where(x => x.ProjectId == projectId).Select(x => x.Id).FirstOrDefaultAsync();

            return await _context.ResourceOwners
                .Where(ro => ro.GroupId == GroupId)
                .Select(ro => ro.UserId)
                .ToListAsync();
        }
    }
}
