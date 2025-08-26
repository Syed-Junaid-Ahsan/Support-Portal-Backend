using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{

    public interface IOrganizationRepository 
    {
        Task<IEnumerable<Organization>> GetAllOrganizationAsync();
        Task CreateOrganizationAsync(Organization organization);
        Task<List<string>> GetAllOrganizationNameAsync();
        Task<Organization> GetAllOrganizationbyId(int id);
        Task<bool> DeleteOrganizationAsync(Organization organization);
        Task<bool> OrganizationNameExistsAsync(string name, int excludeId);
        Task<List<User>> getAllUserAsync();
    }

    public class OrganizationRepository : IOrganizationRepository
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Organization> _dbSet;

        public OrganizationRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<Organization>();
        }

        public async Task<IEnumerable<Organization>> GetAllOrganizationAsync()
        {
            return await _dbSet
                .Include(x => x.Users.Where(u => u.DeletedAt == null))
                .OrderByDescending(x => x.Id)
                .ToListAsync();
        }

        public async Task<List<string>> GetAllOrganizationNameAsync()
        {
            return await _dbSet.Select(x => x.Name).ToListAsync();
        }

        public async Task<bool> OrganizationNameExistsAsync(string name, int excludeId)
        {
            return await _dbSet.AnyAsync(x => x.Name == name && x.Id != excludeId);
        }

        public async Task CreateOrganizationAsync(Organization organization)
        {
            _dbSet.Add(organization);
            await _context.SaveChangesAsync();
        }

        public async Task<Organization> GetAllOrganizationbyId(int id)
        {
            return await _dbSet
                .Include(x => x.Users.Where(u => u.DeletedAt == null))
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<List<User>> getAllUserAsync()
        {
            return await _context.Users
                .Where(u => u.OrganizationId == null && u.DeletedAt == null)
                .ToListAsync();
        }

        //public async Task<List<User>> getAllUserAsync() 
        //{
        //   return await _context.Users.Where(u => u.OrganizationId == null).ToListAsync();
        //}

        public async Task<bool> DeleteOrganizationAsync(Organization organization)
        {
            var rows = await _context.Users.Where(u => u.OrganizationId == organization.Id).ToListAsync();

            if (rows != null) 
            {
                foreach (var row in rows) 
                {
                   row.OrganizationId = null; // Unassign users from the organization
                }
            }
            _dbSet.Remove(organization);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
