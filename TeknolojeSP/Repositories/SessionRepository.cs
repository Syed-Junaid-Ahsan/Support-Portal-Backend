using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{
    public interface ISessionRepository
    {
        Task AddAsync(Session entity);
        Task<Session> GetByJtiAsync(string jti);
        Task UpdateAsync(Session entity);
    }
    public class SessionRepository : ISessionRepository
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Session> _dbSet;
        public SessionRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<Session>();
        }
        public async Task AddAsync(Session entity)
        {
            await _dbSet.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        //public async Task<Session> GetByJtiAsync(string jti)
        //{
        //    return await _context.Sessions.FirstOrDefaultAsync();
        //}

        public async Task<Session> GetByJtiAsync(string jti)
        {
            return await _context.Sessions
                .Where(s => s.AccessTokenJti == jti && s.RevokedAt == null)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task UpdateAsync(Session entity)
        {
            _context.Sessions.Update(entity);
            await _context.SaveChangesAsync();
        }
    }
}
