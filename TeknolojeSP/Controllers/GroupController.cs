using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTOs.GroupDTO;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GroupController : ControllerBase
    {
        private readonly IGroupService _groupService;

        public GroupController(IGroupService groupService)
        {
            _groupService = groupService;
        }

        [Authorize(Policy = "Permission:system-setup.groups.view")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _groupService.GetAllAsync();
            return Ok(result);
        }

        [Authorize(Policy = "Permission:system-setup.groups.create")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrUpdateGroupDTO dto)
        {
            try
            {
                var success = await _groupService.CreateAsync(dto);

                if (!success)
                    return Conflict(new { message = "Group with this name already exists." });

                return Ok(new { message = "Group created successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "Permission:system-setup.groups.edit")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateOrUpdateGroupDTO dto)
        {
            try
            {
                await _groupService.UpdateAsync(id, dto);
                return Ok(new { message = "Group updated successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "Permission:system-setup.groups.delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            (bool isSuccess, string message) = await _groupService.DeleteAsync(id);

            if (!isSuccess)
            {
                if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    return NotFound(new { message });

                return Conflict(new { message }); 
            }

            return Ok(new { message });
        }
    }
}