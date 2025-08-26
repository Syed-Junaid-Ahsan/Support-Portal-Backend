using TeknolojeSP.DTOs.AuditLogDTO;
using TeknolojeSP.Models;
using Microsoft.EntityFrameworkCore;

namespace TeknolojeSP.Repositories {

    public interface IAuditLogRepository {
        Task AddAsync(AuditLog entity);
        Task<(IEnumerable<AuditLog>, int)> GetFilteredAsync(AuditLogFilterRequestDTO request);
    }
    public class AuditLogRepository : IAuditLogRepository {

        private readonly AppDbContext _context;
        private readonly DbSet<AuditLog> _dbSet;

        public AuditLogRepository(AppDbContext context) {
            _context = context;
            _dbSet = context.Set<AuditLog>();
        }

        public async Task AddAsync(AuditLog entity) {
            await _dbSet.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<(IEnumerable<AuditLog>, int)> GetFilteredAsync(AuditLogFilterRequestDTO request) {
            var query = _context.AuditLogs.
                Include(u => u.User).
                AsQueryable();

            if(!string.IsNullOrWhiteSpace(request.Action))
                query = query.Where(l => l.Action == request.Action);

            if(!string.IsNullOrWhiteSpace(request.EntityType))
                query = query.Where(l => l.EntityType == request.EntityType);

            if(request.FromDate.HasValue)
                query = query.Where(l => l.Timestamp >= request.FromDate.Value);

            if(request.ToDate.HasValue)
                query = query.Where(l => l.Timestamp <= request.ToDate.Value);

            var totalCount = await query.CountAsync();

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            return (logs, totalCount);
        }

    }
}
