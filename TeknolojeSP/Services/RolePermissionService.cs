using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.RoleDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface IRolePermissionService
    {
        Task<(bool isSuccess, string message)> CreateAsync(CreateOrUpdateRoleDTO dto);     
    }

    public class RolePermissionService : IRolePermissionService
    {
        private readonly IRolePermissionRepository _roleRepository;
        private readonly AppDbContext _context;

        public  RolePermissionService(IRolePermissionRepository rolePermissionRepository, AppDbContext appContext) 
        {
            _context = appContext;
            _roleRepository = rolePermissionRepository;
        }

        public async Task<(bool isSuccess, string message)> CreateAsync(CreateOrUpdateRoleDTO dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var existingRoles = new[] { "SYSTEM_ADMIN", "CLIENT", "DEVELOPER", "QA" };
                if (await _context.Roles.AnyAsync(r => r.Name == dto.Name))
                    throw new InvalidOperationException("Role of same name already exists");

                var role = await _roleRepository.GetByIdWithPermissionsAsync(dto.Id);
                if (role != null) return (false, "Role already exists.");
                
                var permissions = await _roleRepository.GetPermissionsByIdsAsync(dto.Permissions.Select(p => p.Id).ToList());
                
                role = new Role
                {
                    Name = dto.Name,
                    Permissions = permissions
                };
                
                await _roleRepository.AddAsync(role);
                await transaction.CommitAsync();  

                return (true, "Role created successfully.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, ex.Message);
            }
        }
    }
}
