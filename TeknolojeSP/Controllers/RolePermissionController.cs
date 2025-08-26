using TeknolojeSP.DTO.AuthDTO;
using TeknolojeSP.DTOs.RoleDTO;
using TeknolojeSP.DTOs.RolePermissionDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace TeknolojeSP.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class RolePermissionController : ControllerBase {

        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IRolePermissionService _rolePermissionService;

        public RolePermissionController(
            IRolePermissionRepository rolePermissionRepository, 
            IRolePermissionService rolePermissionService
            )
        {
            _rolePermissionRepository = rolePermissionRepository;
            _rolePermissionService = rolePermissionService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllRoles()
        {
            var roles = await _rolePermissionRepository.GetAllRolesAsync();

            var roleDTOs = roles.Select(role => new ReadRoleDTO
            {
                Id = role.Id,
                Name = role.Name,
                Permissions = role.Permissions.Select(x=>new ReadPermissionDTO {
                    Id = x.Id,
                    Name = x.Name
                }).ToList()
            }).ToList();
            
            return Ok(roleDTOs);
        }

        [HttpGet("Permission")]
        public async Task<IActionResult> GetAllPermissions() {

            var permissions = await _rolePermissionRepository.GetAllPermissionsAsync();
            var result = permissions.Select(p => new ReadPermissionDTO
            {
                Id = p.Id,
                Name = p.Name
            }).ToList();
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRole([FromBody] CreateOrUpdateRoleDTO dto)
        {

            if (!ModelState.IsValid)
                return BadRequest(new{ message = "All fields are required."});           

            var result = await _rolePermissionService.CreateAsync(dto);

            if (!result.isSuccess)
                return Conflict(new { message = result.message, success = false });
            
            return Ok(new { message = result.message, success = true }); 
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] CreateOrUpdateRoleDTO dto) {
           
            if (!ModelState.IsValid)
                return BadRequest(new { message = "All fields are required." });

            if (id != dto.Id) 
                return BadRequest(new { message = "Route id and body id do not match", success = false });    

            try
            {
                await _rolePermissionRepository.UpdateAsync(dto);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message, success = false });
            }

            return Ok(new { message = "Role updated successfully.", success = true });

        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRole(int id) 
        {
            var (success, message) = await _rolePermissionRepository.DeleteAsync(id);

            if (!success)
                return BadRequest(new { message, success = false });

            return Ok(new { message, success = true });
        }

    }
}
