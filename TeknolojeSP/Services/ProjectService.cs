using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTOs.Project;
using TeknolojeSP.DTOs.RoleDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface IProjectService
    {
        Task<IEnumerable<ProjectDTO>> GetAllProjectAsync();
        Task<(bool isSuccess, string message)> CreateProjectAsync(ProjectDTO Pro);
        Task<(bool IsSuccess, string Message, ProjectDTO? Data)> GetRowByIdAsync(int id);
        Task<(bool IsSuccess, string Message)> UpdateProject(ProjectDTO dto);
        Task<(bool IsSuccess, string Message)> DeleteProjectById(int id);
      
    }

    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _projectRepository;

        public ProjectService(IProjectRepository projectRepository)
        {
            _projectRepository = projectRepository;
        }


        public async Task<IEnumerable<ProjectDTO>> GetAllProjectAsync() 
        {
            var rows = await _projectRepository.GetAllProjectsAsync();
            if (rows == null || !rows.Any())
            {
                return new List<ProjectDTO>();
            }
            return rows.Select(p => new ProjectDTO { Id = p.Id, Name = p.Name }).ToList();
        }

        public async Task<(bool isSuccess, string message)> CreateProjectAsync(ProjectDTO Pro)
        {
            var name = await _projectRepository.GetAllProjectNameAsync();
            if (name.Contains(Pro.Name))
            {
                return (false, "Project Name already exists.");
            }

            var project = new Project
            {
                Name = Pro.Name,
            };

            await _projectRepository.AddAsync(project);
            return (true, "Project Name Add successfully.");
        }

        public async Task<(bool IsSuccess, string Message, ProjectDTO? Data)> GetRowByIdAsync(int id)
        {
            var row = await _projectRepository.GetRowForEditAsync(id);

            if (row == null) return (false, "Project Name Not Found", null);

            return (true, "Success", new ProjectDTO
            {
                Id = row.Id,
                Name = row.Name
            });
        }

        public async Task<(bool IsSuccess, string Message)> UpdateProject(ProjectDTO dto)
        {
            var names = await _projectRepository.GetAllProjectNameAsync();
            if (names.Contains(dto.Name))
            {
                return (false, "Project Name already exists.");
            }

            var project = await _projectRepository.GetRowForEditAsync(dto.Id);

            project.Name = dto.Name;

            await _projectRepository.UpdateAsync(project);

            return (true, "Project Name updated successfully.");
        }

        public async Task<(bool IsSuccess, string Message)> DeleteProjectById(int id)
        {
            var row = await _projectRepository.GetDeleteProjectRowAsync(id);

            if (row == null)
            {
                return (false, "Project not Found");
            }

            if (row.Groups.Any()) return (false, "Project cannot be deleted as it is linked to one or more groups with associated activities.");

            var deleted = await _projectRepository.DeleteProjectAsync(row);
            if (!deleted)
                return (false, "An error occurred while deleting the project Name.");

            return (true, "Project Name deleted successfully.");
        }


    }
}
