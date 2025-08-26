using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.Project;
using TeknolojeSP.DTOs.RoleDTO;
using TeknolojeSP.Models;

namespace TeknolojeSP.Repositories
{

    public interface IProjectRepository
    {
        Task<IEnumerable<Project>> GetAllProjectsAsync();
        Task<List<string>> GetAllProjectNameAsync();
        Task AddAsync(Project project);
        Task<Project> GetRowForEditAsync(int id);
        Task UpdateAsync(Project project);
        Task<Project> GetDeleteProjectRowAsync(int id);
        Task<bool> DeleteProjectAsync(Project project);
    }

    public class ProjectRepository : IProjectRepository
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Project> _dbSet;

        public ProjectRepository(AppDbContext context)
        {
            _dbSet = context.Set<Project>();
            _context = context;
        }

        public async Task<IEnumerable<Project>> GetAllProjectsAsync()
        {
             return await _dbSet.OrderByDescending(p => p.Id).ToListAsync();
        }

        public async Task<List<string>> GetAllProjectNameAsync() 
        {
            return await _dbSet.Select(x=>x.Name).ToListAsync();
        }

        public async Task AddAsync(Project project)
        {
            _dbSet.Add(project);
            await _context.SaveChangesAsync();
        }

        public async Task<Project> GetRowForEditAsync(int id) 
        {
            return await _dbSet.FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task UpdateAsync(Project project)
        {
            _dbSet.Update(project);
            await _context.SaveChangesAsync();
        }

        public async Task<Project> GetDeleteProjectRowAsync(int id) 
        {
           return await _dbSet.Include(x=>x.Groups).FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<bool> DeleteProjectAsync(Project project)
        {
            _dbSet.Remove(project);
            await _context.SaveChangesAsync();
            return true;
        }

    }
}
