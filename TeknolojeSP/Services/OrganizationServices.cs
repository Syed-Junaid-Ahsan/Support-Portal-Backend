using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTO.UserDTO;
using TeknolojeSP.DTOs.OrganizationDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface IOrganizationServices
    {
        Task<IEnumerable<OrganizationDTO>> GetOrganizationAsync();
        Task<(bool isSuccess, string message)> CreateOrganizationAsync(OrganizationCreateDTO dto);
        Task<OrganizationDTO> GetOrganizationByIdAsync(int id);
        Task<(bool isSuccess, string message)> UpdateOrganizationAsync(OrganizationDTO dto);
        Task<(bool IsSuccess, string Message)> DeleteOrganizationByIdAsync(int id);
        Task<List<OrganizationMembersDTO>> GetAllNonAssignUser();
    }

    public class OrganizationServices : IOrganizationServices
    {

        private readonly IOrganizationRepository _IOrganizationRepository;
        private readonly AppDbContext _context;

        public OrganizationServices(IOrganizationRepository iorganizationRepository, AppDbContext AppDbcontext) 
        {
            _IOrganizationRepository  = iorganizationRepository;
            _context = AppDbcontext;
        }

        public async Task<IEnumerable<OrganizationDTO>> GetOrganizationAsync() 
        {
           var rows = await _IOrganizationRepository.GetAllOrganizationAsync();

            return rows.Select(x => new OrganizationDTO
            {
                Id = x.Id,
                Name = x.Name,
                Location = x.Location,
                Users = x.Users.Where(u => u.DeletedAt == null).Select(u => new OrganizationMembersDTO
                {
                    Id = u.Id,
                    Name = $"{u.FirstName} {u.LastName}"
                }).ToList()
            }).ToList();
        }

        public async Task<(bool isSuccess, string message)> CreateOrganizationAsync(OrganizationCreateDTO dto)
        {
            var name = await _IOrganizationRepository.GetAllOrganizationNameAsync();

            if (name.Contains(dto.Name))
            {
                return (false, "Organization Name already exists.");
            }

            Organization obj = new Organization
            {
                Name = dto.Name,
                Location = dto.Location
            };

            await _IOrganizationRepository.CreateOrganizationAsync(obj);

            var userIds = dto.userIds.ToList();

            if (dto.userIds.Any())
            {
                var usersToUpdate = await _context.Users
                    .Where(u => userIds.Contains(u.Id) && u.DeletedAt == null)
                    .ToListAsync();

                foreach (var u in usersToUpdate)
                {
                    u.OrganizationId = obj.Id;
                }

                var rejectedIds = userIds.Except(usersToUpdate.Select(u => u.Id)).ToList();
                if (rejectedIds.Any())
                {
                    return (false, $"Organization created, but these users were not assigned because they are deleted: {string.Join(", ", rejectedIds)}");
                }
            }

            await _context.SaveChangesAsync();
            return (true, "Organization added successfully.");
        }

        public async Task<OrganizationDTO> GetOrganizationByIdAsync(int id) 
        {
            var row = await _IOrganizationRepository.GetAllOrganizationbyId(id);
            OrganizationDTO obj= new OrganizationDTO
            {
                Id = row.Id,
                Name = row.Name,
                Location = row.Location,
                Users = row.Users.Select(u => new OrganizationMembersDTO
                {
                    Id = u.Id,
                    Name = $"{u.FirstName} {u.LastName}"
                }).ToList()
            };
            return obj;
        }

        public async Task<(bool isSuccess, string message)> UpdateOrganizationAsync(OrganizationDTO dto)
        {
            var nameExists = await _IOrganizationRepository.OrganizationNameExistsAsync(dto.Name, dto.Id);
            if (nameExists)
            {
                return (false, "Organization Name already exists.");
            }

            var existingOrganization = await _IOrganizationRepository.GetAllOrganizationbyId(dto.Id);
            if (existingOrganization == null)
            {
                return (false, "Organization not found.");
            }

            existingOrganization.Name = dto.Name;
            existingOrganization.Location = dto.Location;

            var currentUsers = await _context.Users
                .Where(x => x.OrganizationId == dto.Id)
                .ToListAsync();

            var updatedUserIds = dto.Users?.Select(u => u.Id).ToList() ?? new List<int>();

            foreach (var user in currentUsers)
            {
                if (!updatedUserIds.Contains(user.Id))
                {
                    user.OrganizationId = null;
                }
            }

            var usersToUpdate = await _context.Users
                .Where(x => updatedUserIds.Contains(x.Id) && x.DeletedAt == null)
                .ToListAsync();

            foreach (var user in usersToUpdate)
            {
                user.OrganizationId = dto.Id;
            }

            var rejectedIds = updatedUserIds.Except(usersToUpdate.Select(u => u.Id)).ToList();

            await _context.SaveChangesAsync();

            if (rejectedIds.Any())
            {
                return (true, $"Organization updated, but these users were not assigned because they are deleted: {string.Join(", ", rejectedIds)}");
            }

            return (true, "Organization updated successfully.");
        }


        public async Task<List<OrganizationMembersDTO>> GetAllNonAssignUser()
        {
            var rows = await _IOrganizationRepository.getAllUserAsync();

            return rows.Select(u => new OrganizationMembersDTO
            {
                Id=u.Id,
                Name = $"{u.FirstName} {u.LastName}"
            }).ToList();
        }

        public async Task<(bool IsSuccess, string Message)> DeleteOrganizationByIdAsync(int id) 
        {
            var existingOrganization = await _IOrganizationRepository.GetAllOrganizationbyId(id);

            if (existingOrganization == null)
            {
                return (false, "Organization not Found");
            }

            if (existingOrganization.Users.Any()) 
            {
                return (false, "Organization cannot be deleted as it is linked to one or more Users with associated activities."); //This will change in the future when the organization is linked with another table — meaning, to confirm whether any activity has occurred in the organization or not.
            }


            var deleted = await _IOrganizationRepository.DeleteOrganizationAsync(existingOrganization);
            if (!deleted)
                return (false, "An error occurred while deleting the Organization.");

            return (true, "Organization deleted successfully.");
        }
    }
}

