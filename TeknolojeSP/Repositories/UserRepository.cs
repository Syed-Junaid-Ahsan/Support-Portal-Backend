using Azure.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TeknolojeSP.Helpers;
using TeknolojeSP.Models;
using TeknolojeSP.Services;

namespace TeknolojeSP.Repositories
{
    public interface IUserRepository
    {
        Task<List<int>> FilterDeletedUserIds(List<int> userIds);
        Task<IEnumerable<User>> GetAllAsync();
        Task<IEnumerable<User>> GetAllByRoleIdAsync(int roleId);
        Task<User?> GetByIdAsync(int id);
        Task<List<int>> GetClientUserByIdAsync(List<int> id);
        Task<List<User>> GetByIdsAsync(List<int> ids);
        Task<User?> GetByEmailAsync(string email);
        Task AddAsync(User entity);
        Task UpdateAsync(User entity);
        Task<bool> UpdatePasswordOnlyAsync(int userId, string hashedPassword);
        Task<bool> DeleteAsync(int id);
        Task UpdateResetTokenAsync(int userId, string token, DateTimeOffset expiresAtUtc);
        Task<(string? Hash, DateTimeOffset? ExpiresAt, int? UserId)> GetByResetTokenAsync(string token);
        Task UpdatePasswordHashAsync(int userId, string hash);      
        Task<Group?> FindUserExistInGroupAsync(int Id);
    }

    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;
        private readonly DbSet<User> _dbSet;
        private readonly IUserContextService _userContextService;

        public UserRepository(AppDbContext context, IUserContextService userContextService)
        {
            _context = context;
            _dbSet = context.Set<User>();
            _userContextService = userContextService;
        }
        public async Task<List<int>> FilterDeletedUserIds(List<int> userIds)
        {
            return await _context.Users
                .Where(u => userIds.Contains(u.Id) && u.DeletedAt == null)
                .Select(u => u.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            return await _dbSet.
                Where(u => u.DeletedAt == null).
                Include(r => r.Organization).
                Include(r => r.Role).
                OrderByDescending(u => u.Id).
                ToListAsync();
        }

        public async Task<IEnumerable<User>> GetAllByRoleIdAsync(int roleId)
        {
            return await _dbSet.
                Where(u => u.RoleId == roleId && u.DeletedAt == null).
                Restrict(_userContextService).
                OrderByDescending(u => u.Id). 
                ToListAsync();
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _dbSet.
                Where(u => u.DeletedAt == null && u.Id == id).
                Include(r => r.Organization).
                Include(r => r.Role)
                .FirstOrDefaultAsync();
        }

        public async Task<List<int>> GetClientUserByIdAsync(List<int> id)
        {
            return await _dbSet
                  .Where(u => u.DeletedAt == null && id.Contains(u.Id))
                  .Include(r => r.Organization)
                  .Include(r => r.Role)
                  .Select(x => x.Id)
                  .ToListAsync();
        }

        public async Task<List<User>> GetByIdsAsync(List<int> ids)
        {
            return await _dbSet
                .Where(u => ids.Contains(u.Id) && u.DeletedAt == null)
                .Include(u => u.Role)
                .ToListAsync();
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet
                .Where(u => u.DeletedAt == null && u.Email == email)
                .Include(u => u.Role)
                    .ThenInclude(r => r.Permissions)
                .Include(u => u.Sessions)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == email);
        }


        public async Task AddAsync(User entity)
        {
            await _dbSet.AddAsync(entity);
        }

        public async Task UpdateAsync(User entity)
        {
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> UpdatePasswordOnlyAsync(int userId, string hashedPassword)
        {
            var user = new User { Id = userId };
            _dbSet.Attach(user);
            user.PasswordHash = hashedPassword;
            _context.Entry(user).Property(u => u.PasswordHash).IsModified = true;
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var user = await _dbSet
                .Include(u => u.Sessions)
                .Include(u => u.AuditLogs)
                .Include(u => u.Resources)
                .ThenInclude(r => r.Group)
                .Include(u => u.Clients)
                .ThenInclude(c => c.Group)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return false;

            bool hasSessions = user.Sessions.Any();
            bool hasAuditLogs = user.AuditLogs.Any(); 
            bool isInResources = await _context.Resources.AnyAsync(r => r.UserId == id);

            var Resources = user.Resources.ToList();
            var Clients = user.Clients.ToList();
            List<int> projectId= new List<int>();

            if ((user.Role.Name == "DEVELOPER" || user.Role.Name == "QA" )&& Resources.Count > 0)
            {
                 projectId = Resources.Select(r => r.Group.ProjectId).ToList();
            }
            else if (user.Role.Name == "CLIENT" && Clients.Count > 0) 
            {
                 projectId = Clients.Select(r => r.Group.ProjectId).ToList();
            }

            if (!projectId.IsNullOrEmpty() || projectId.Count > 0) 
            {
                foreach (var project in projectId) 
                {                
                   bool exist = await _context.Tickets.Where(x => x.ProjectId == project && x.Status != "Closed").AnyAsync();
                   if (exist) return false;
                }
               
            }           

            if (hasSessions || hasAuditLogs || isInResources)
            {
                user.Status = false;  
                user.DeletedAt = DateTimeOffset.UtcNow;
                //user.FirstName = "Deleted";
                //user.LastName = "User";
                user.Email = $"deleted_{user.Id}@example.com";

                _dbSet.Update(user);
            }
            else
            {
                _dbSet.Remove(user);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task UpdateResetTokenAsync(int userId, string token, DateTimeOffset expiresAtUtc)
        {
            var user = new User
            {
                Id = userId,
                ResetToken = token,
                ResetTokenExpiresAt = expiresAtUtc
            };

            _dbSet.Attach(user);
            _context.Entry(user).Property(u => u.ResetToken).IsModified = true;
            _context.Entry(user).Property(u => u.ResetTokenExpiresAt).IsModified = true;

            await _context.SaveChangesAsync();
        }

        public async Task<(string? Hash, DateTimeOffset? ExpiresAt, int? UserId)> GetByResetTokenAsync(string token)
        {
            var row = await _context.Users
                .AsNoTracking()
                .Where(u => u.ResetToken == token && u.DeletedAt == null)
                .Select(u => new
                {
                    u.PasswordHash,
                    u.ResetTokenExpiresAt,
                    u.Id
                })
                .FirstOrDefaultAsync();
            return row == null
                ? (null, null, null)
                : (row.PasswordHash, row.ResetTokenExpiresAt, (int?)row.Id);
        }

        public async Task UpdatePasswordHashAsync(int userId, string hash)
        {
            var stub = new User { Id = userId };
            _dbSet.Attach(stub);
            stub.PasswordHash = hash;
            _context.Entry(stub).Property(u => u.PasswordHash).IsModified = true;
            stub.ResetToken = null;
            stub.ResetTokenExpiresAt = null;
            _context.Entry(stub).Property(u => u.ResetToken).IsModified = true;
            _context.Entry(stub).Property(u => u.ResetTokenExpiresAt).IsModified = true;
            await _context.SaveChangesAsync();
        }

        public async Task<Group?> FindUserExistInGroupAsync(int userId)
        {
            if (userId <= 0)
                return null;

            var group = await _context.Resources
                                      .Where(r => r.UserId == userId)
                                      .Select(r => r.Group)
                                      .FirstOrDefaultAsync();

            if (group != null)
                return group;

            group = await _context.ResourceOwners
                                  .Where(ro => ro.UserId == userId)
                                  .Select(ro => ro.Group)
                                  .FirstOrDefaultAsync();

            if (group != null)
                return group;

            group = await _context.Clients
                                  .Where(c => c.UserId == userId)
                                  .Select(c => c.Group)
                                  .FirstOrDefaultAsync();

            return group; 
        }

    }
}
