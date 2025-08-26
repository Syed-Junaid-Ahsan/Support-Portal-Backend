using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTOs.Project;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProjectController : ControllerBase
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IProjectService _projectService;

        public ProjectController(IProjectRepository projectRepository, IProjectService projectService)
        {
            _projectRepository = projectRepository;
            _projectService = projectService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllProjects()
        {
            var projects = await _projectService.GetAllProjectAsync(); 

            return Ok(projects);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProject([FromBody] ProjectDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Project Name are required." });

            var result = await _projectService.CreateProjectAsync(dto);

            if (!result.isSuccess)
                return Conflict(new { message = result.message, success = false });

            return StatusCode(201, new { message = result.message, success = true });

        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetProjectForEditById(int id)
        {
            var result = await _projectService.GetRowByIdAsync(id);

            if (!result.IsSuccess)
                return NotFound(new { message = result.Message, success = false, });

            return Ok(result.Data);
        }

        [HttpPut]
        public async Task<IActionResult> EditProject([FromBody] ProjectDTO dto)
        {
            var result = await _projectService.UpdateProject(dto);
            if (!result.IsSuccess)
                return Conflict(new { message = result.Message, success = false });

            return Ok(new { message = result.Message, success = true });
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteProject(int id) 
        {
            var result = await _projectService.DeleteProjectById(id);
            if (!result.IsSuccess)
                return NotFound(new { message = result.Message, success = false });

            return Ok(new { message = result.Message, success = true });
        }
    }
}
