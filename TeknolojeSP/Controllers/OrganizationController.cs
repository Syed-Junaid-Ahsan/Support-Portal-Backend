using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTOs.OrganizationDTO;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrganizationController : ControllerBase
    {
        private readonly IOrganizationServices _iorganizationServices;

        public OrganizationController(IOrganizationServices iorganizationServices)
        {
            _iorganizationServices = iorganizationServices;
        }

        [Authorize(Policy = "Permission:system-setup.organizations.view")]
        [HttpGet]
        public async Task<IActionResult> GetAllOrganization() 
        {
            var result = await _iorganizationServices.GetOrganizationAsync(); 
            return Ok(result);
        }

        [Authorize(Policy = "Permission:system-setup.organizations.view")]
        [HttpGet("unassigned")]
        public async Task<IActionResult> GetAllUnAssignUser()
        {
            var result = await _iorganizationServices.GetAllNonAssignUser();
            if (result == null || !result.Any()) return NotFound(new { message = "No Users found." });
            return Ok(result);
        }

        [Authorize(Policy = "Permission:system-setup.organizations.create")]
        [HttpPost]
        public async Task<IActionResult> CreateOrganization(OrganizationCreateDTO dto)
        {
            if (dto.userIds == null || !dto.userIds.Any(id => id != 0))
            {
                return BadRequest(new{success = false, message = "At least one valid User ID is required."});
            }

            var result = await _iorganizationServices.CreateOrganizationAsync(dto);

            if (!result.isSuccess)
                return Conflict(new { message = result.message, success = false });

            return StatusCode(201,new { message = result.message, success = true });
        }

        [Authorize(Policy = "Permission:system-setup.organizations.view")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrganizationById(int id)
        {
            var result = await _iorganizationServices.GetOrganizationByIdAsync(id);
            if (result == null)
                return NotFound(new { message = "Organization not found" });

            return Ok(result);
        }

        [Authorize(Policy = "Permission:system-setup.organizations.edit")]
        [HttpPut]
        public async Task<IActionResult> UpdateOrganization(OrganizationDTO dto)
        {
            var result = await _iorganizationServices.UpdateOrganizationAsync(dto);

            if (!result.isSuccess)
            {
                if (result.message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                    return Conflict(new { message = result.message });

                if (result.message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    return NotFound(new { message = result.message });

                return BadRequest(new { message = result.message });
            }

            return Ok(new { message = result.message});
        }


        [Authorize(Policy = "Permission:system-setup.organizations.delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrganization(int id) 
        {
            var result = await _iorganizationServices.DeleteOrganizationByIdAsync(id);
            if (!result.IsSuccess)
                return NotFound(new { message = result.Message, success = false });

            return Ok(new { message = result.Message, success = true });
        }
    }
}
