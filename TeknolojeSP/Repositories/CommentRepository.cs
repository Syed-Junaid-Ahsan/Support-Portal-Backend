using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface ICommentRepository
    {
        Task<List<Comment>> GetAllCommentAsync(int Ticketid);
        Task CreateCommentAsync(Comment comment);
        Task CreateTicketAttachmentAsync(CommentAttachment commentAttachment);
        Task<(bool found, List<CommentAttachment> attachments)> GetDeleteCommentByIdsAsync(int id);
        Task<string> GetTicket(int ticketId);
    }

    public class CommentRepository : ICommentRepository
    {
        private readonly AppDbContext _context;

        public CommentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Comment>> GetAllCommentAsync(int Ticketid) 
        {
           return await _context.Comments
                .Where(c => c.TicketId == Ticketid)
                .Include(u => u.User)
                .Include(c => c.CommentAttachments)
                .ToListAsync();
        }

        public async Task CreateCommentAsync(Comment comment) 
        {
            await _context.Comments.AddAsync(comment);
            await _context.SaveChangesAsync();
        }

        public async Task CreateTicketAttachmentAsync(CommentAttachment commentAttachment)
        {
            await _context.CommentAttachments.AddAsync(commentAttachment);
            await _context.SaveChangesAsync();
        }

        public async Task<string> GetTicket(int ticketId)
        {
          return  await _context.Tickets.Where(x => x.Id == ticketId).Select(s=>s.Status).FirstOrDefaultAsync();
        }

        public async Task<(bool found, List<CommentAttachment> attachments)> GetDeleteCommentByIdsAsync(int id) 
        {
            var comment = await _context.Comments
                .Include(x => x.CommentAttachments)
                .FirstOrDefaultAsync(x => x.Id == id);

            if(comment == null)
                return (false, null);

            var attachments = comment.CommentAttachments.ToList();

            if (attachments.Any())
            {
                _context.CommentAttachments.RemoveRange(attachments);
            }

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return (true, attachments);
        }
    }
}
