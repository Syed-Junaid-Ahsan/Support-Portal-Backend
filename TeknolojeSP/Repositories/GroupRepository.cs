using TeknolojeSP.DTOs.GroupDTO;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Helpers;
using TeknolojeSP.Models;
using TeknolojeSP.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace TeknolojeSP.Repositories
{
    public interface IGroupRepository
    {
        Task<List<Group>> GetAllAsync();
        Task<Group?> GetByIdAsync(int id);
        Task<bool> CreateAsync(Group group, List<int> resourceUserIds, List<int> ownerUserIds, List<int> ClientIds);
        Task UpdateAsync(Group group, List<int> resourceUserIds, List<int> ownerUserIds, List<int> clientUserIds);
        Task<(bool IsSuccess, string Message)> DeleteAsync(int id);
        Task<bool> HasAnyOpenTicketsInGroupAsync(int groupId, List<int> userIds);
        Task<Group> GetByIdWithResourcesAsync(int id);
        Task<List<Ticket>> GetAllTicketAsync(List<int> ticketIds);
        Task<List<User>> GetAllUserAsync(List<int> validateUserId);
    }
    public class GroupRepository : IGroupRepository
    {
        private readonly AppDbContext _context;
        public GroupRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Group>> GetAllAsync()
        {
            var groups = await _context.Groups
                .Include(g => g.Project)
                .Include(g => g.Clients)
                    .ThenInclude(r => r.User)
                .Include(g => g.Resources)
                    .ThenInclude(r => r.User)
                .Include(g => g.ResourceOwners)
                    .ThenInclude(ro => ro.User)
                .OrderByDescending(g => g.Id)
                .ToListAsync();

            return groups;
        }

        public async Task<Group?> GetByIdAsync(int id)
        {
            return await _context.Groups.FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<bool> CreateAsync(Group group, List<int> resourceUserIds, List<int> ownerUserIds, List<int> ClientIds)
        {
            _context.Groups.Add(group);
            await _context.SaveChangesAsync();

            var resources = resourceUserIds.Select(uid => new Resource
            {
                GroupId = group.Id,
                UserId = uid
            }).ToList();

            var resourceOwners = ownerUserIds.Select(uid => new ResourceOwner
            {
                GroupId = group.Id,
                UserId = uid
            }).ToList();

            var clients = ClientIds.Select(cId => new Client
            {
                GroupId = group.Id,
                UserId = cId,

            }).ToList();

            _context.Resources.AddRange(resources);
            _context.ResourceOwners.AddRange(resourceOwners);
            await _context.Clients.AddRangeAsync(clients);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task UpdateAsync(Group group, List<int> resourceUserIds, List<int> ownerUserIds, List<int> clientUserIds)
        {
            var existingGroup = await _context.Groups
                .Include(g => g.Resources)
                .Include(g => g.ResourceOwners)
                .Include(g => g.Clients)
                .FirstOrDefaultAsync(g => g.Id == group.Id);

            if (existingGroup == null)
                throw new InvalidOperationException("Group not found.");

            existingGroup.Name = group.Name;
            existingGroup.ProjectId = group.ProjectId;

            _context.ResourceOwners.RemoveRange(existingGroup.ResourceOwners);
            _context.Resources.RemoveRange(existingGroup.Resources);
            _context.Clients.RemoveRange(existingGroup.Clients);

            var newResourceOwners = ownerUserIds.Select(uid => new ResourceOwner
            {
                GroupId = group.Id,
                UserId = uid
            });

            var newResources = resourceUserIds.Select(uid => new Resource
            {
                GroupId = group.Id,
                UserId = uid
            });

            var newclients = clientUserIds.Select(cId => new Client
            {
                GroupId = group.Id,
                UserId = cId
            });

            _context.ResourceOwners.AddRange(newResourceOwners);
            _context.Resources.AddRange(newResources);
            _context.Clients.AddRange(newclients);

            await _context.SaveChangesAsync();
        }

        public async Task<(bool IsSuccess, string Message)> DeleteAsync(int id)
        {
            var group = await _context.Groups
                .Include(g => g.Clients)
                .Include(g => g.Resources)
                .Include(g => g.ResourceOwners)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (group == null)
                return (false, "Group not found.");

            _context.Resources.RemoveRange(group.Resources);
            _context.ResourceOwners.RemoveRange(group.ResourceOwners);
            _context.Clients.RemoveRange(group.Clients);
            _context.Groups.Remove(group);
            await _context.SaveChangesAsync();

            return (true, "Group deleted successfully.");
        }

        public async Task<bool> HasAnyOpenTicketsInGroupAsync(int projectId, List<int> userIds)
        {
            var ticketIds = await _context.Tickets.Where(t => t.ProjectId == projectId).Select(t => t.Id).ToListAsync();

            if (!ticketIds.Any()) return false;

            var openTicketExists = await _context.TicketHistories
                .Where(th => ticketIds.Contains(th.TicketId))
                .GroupBy(th => th.TicketId)
                .Select(g => g.OrderByDescending(h => h.ChangedDate).FirstOrDefault())
                .AnyAsync(latest => latest.Action != "Closed");

            return openTicketExists;
        }
        public async Task<Group> GetByIdWithResourcesAsync(int id)
        {
            return await _context.Groups
                .Include(g => g.Resources)
                .Include(r=>r.ResourceOwners)
                .Include(c=>c.Clients)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<List<Ticket>> GetAllTicketAsync(List<int> ticketIds) 
        {
           return await _context.Tickets.Where(x => ticketIds.Contains(x.Id) && x.Status != "Closed").Include(x => x.TicketHistories).ToListAsync();
        }

        public async Task<List<User>> GetAllUserAsync(List<int> validateUserId) 
        {
            return await _context.Users.Where(x => validateUserId.Contains(x.Id)).Include(x=>x.Role).ToListAsync();
        }
    }
}
