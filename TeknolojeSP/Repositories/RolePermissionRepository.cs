using TeknolojeSP.DTOs.RoleDTO;
using TeknolojeSP.Models;
using Microsoft.EntityFrameworkCore;

namespace TeknolojeSP.Repositories {

    public interface IRolePermissionRepository
    {
        Task<IEnumerable<Permission>> GetAllPermissionsAsync();
        Task<IEnumerable<Role>> GetAllRolesAsync();
        Task UpdateAsync(CreateOrUpdateRoleDTO dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
        Task<List<Permission>> GetPermissionsByIdsAsync(List<int?> ids);
        Task<Role> GetByIdWithPermissionsAsync(int? id);
        Task AddAsync(Role role);
    }

    public class RolePermissionRepository : IRolePermissionRepository
    {

        private readonly AppDbContext _context;

        public RolePermissionRepository(AppDbContext context) {
            _context = context;
        }

        public async Task<IEnumerable<Permission>> GetAllPermissionsAsync() {
            return await _context.Permissions.AsNoTracking().ToListAsync();
        }

        public async Task<IEnumerable<Role>> GetAllRolesAsync() {
            return await _context.Roles.Include(x => x.Permissions).ToListAsync();
        }

        public async Task<Role> GetByIdWithPermissionsAsync(int? id)
        {
            return await _context.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<Permission>> GetPermissionsByIdsAsync(List<int?> ids)
        {
            return await _context.Permissions.Where(x => ids.Contains(x.Id)).ToListAsync();
        }

        public async Task AddAsync(Role role)
        {
            if (role.Permissions == null || !role.Permissions.Any())
                throw new InvalidOperationException("Permissions cannot be empty when creating a role.");
            _context.Roles.Add(role);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(CreateOrUpdateRoleDTO dto) 
        {
            var permissions = await _context.Permissions
                .Where(p => dto.Permissions.Select(p => p.Id).Contains(p.Id))
                .ToListAsync();
            if (permissions == null || !permissions.Any())
                throw new InvalidOperationException("Permissions cannot be empty when updating a role.");

            var role = await _context.Roles
                .Include(r => r.Permissions)
                .FirstOrDefaultAsync(r => r.Id == dto.Id);

            if (role != null)
            {
                //Only these 4 role names cannot be modified
                var existingRoles = new[] { "SYSTEM_ADMIN", "CLIENT", "DEVELOPER", "QA" };
                if (existingRoles.Contains(role.Name) && role.Name != dto.Name)
                    throw new InvalidOperationException("The role name cannot be modified.");
                else
                    role.Name = dto.Name;

                //if (await _context.Roles.AnyAsync(r => r.Name == dto.Name))
                //    throw new InvalidOperationException("Role of same name already exists");

                //Only SYSTEM_ADMIN permissions cannot be modified
                if (role.Name == "SYSTEM_ADMIN")
                {
                    //check for permissions are not changed 
                    var currentPermIds = role.Permissions.Select(p => p.Id).OrderBy(x => x).ToList();
                    var newPermIds = permissions.Select(p => p.Id).OrderBy(x => x).ToList();
                    if (!currentPermIds.SequenceEqual(newPermIds))
                        throw new InvalidOperationException("The permissions of SYSTEM_ADMIN role cannot be modified.");
                }
                else
                {
                    role.Permissions.Clear();
                    foreach (var perm in permissions)
                    {
                        role.Permissions.Add(perm);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var exist = await _context.Users
                .Where(x => x.RoleId == id && x.DeletedAt == null)
                .FirstOrDefaultAsync();

            if (exist != null)
                return (false, "This role cannot be deleted because it is assigned to a user.");

            var role = await _context.Roles
                .Include(r => r.Permissions)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (role == null)
                return (false, "Role not found.");

            if (role.Name == "SYSTEM_ADMIN" || role.Name == "CLIENT" || role.Name == "QA" || role.Name == "DEVELOPER")
                return (false, $"{role.Name} cannot be deleted.");

            role.Permissions.Clear();
            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();

            return (true, "Role deleted successfully.");
        }

    }
}
