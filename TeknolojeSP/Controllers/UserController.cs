using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTO.UserDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;
using TeknolojeSP.DTO.AuthDTO;
using TeknolojeSP.DTOs.UserDTO;
using System.Data;
using Azure.Core;
using Microsoft.EntityFrameworkCore;
using static System.Net.Mime.MediaTypeNames;
using System.ComponentModel;
using System.Drawing;
using System.Numerics;
using System;
using TeknolojeSP.Enums;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;
        private readonly AppDbContext _context;
        private readonly IPasswordGenerator _passwordGenerator;
        private readonly IUserContextService _userContextService;
        private readonly IAuditLogger _auditLogger;
        public UserController(IConfiguration configuration, IUserRepository userRepository, IEmailService emailService, AppDbContext context, IPasswordGenerator passwordGenerator, IUserContextService userContextService, IAuditLogger auditLogger)
        {
            _configuration = configuration;
            _userRepository = userRepository;
            _emailService = emailService;
            _context = context;
            _userContextService = userContextService;
            _passwordGenerator = passwordGenerator;
            _auditLogger = auditLogger;
        }

        [Authorize(Policy = "Permission:user.view")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserReadDTO>>> GetAll()
        {
            var result = await _userRepository.GetAllAsync();

            var data = result.Select(c => new UserReadDTO
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Email = c.Email,
                Phone = c.Phone,
                Status = c.Status,
                CreatedAt = c.CreatedAt.ToString(),
                RoleId = c.RoleId,
                RoleName = c.Role.Name,
                /*GroupId = c.GroupId ?? 0,*/
                //GroupName = c.Group?.Name ?? "N/A",
                OrganizationId = c.OrganizationId ?? 0,
                OrganizationName = c.Organization?.Name ?? "N/A"
            }).ToList();

            return Ok(data);
        }

        [Authorize(Policy = "Permission:profile.view")]
        [HttpGet("{id}")]
        public async Task<ActionResult<UserReadDTO>> GetById(int id)
        {
            var existing = await _userRepository.GetByIdAsync(id);

            if (existing == null) return NotFound();

            var data = new UserReadDTO
            {
                Id = existing.Id,
                FirstName = existing.FirstName,
                LastName = existing.LastName,
                Email = existing.Email,
                Phone = existing.Phone,
                Status = existing.Status,
                CreatedAt = existing.CreatedAt.ToString(),
                RoleId = existing.RoleId,
                RoleName = existing.Role.Name,
                //GroupId = existing.GroupId ?? 0,
                //GroupName = existing.Group?.Name ?? "N/A",
                OrganizationId = existing.OrganizationId ?? 0,
                OrganizationName = existing.Organization?.Name ?? "N/A"
            };

            return Ok(data);
        }

        [Authorize(Policy = "Permission:user.edit")]
        [HttpPatch("{id}")]
        public async Task<ActionResult<UserDTO>> UpdateById(int id, [FromBody] UserUpdateDTO request)
        {
            if (id != request.Id)
            {
                return BadRequest(new { Message = "Route id does not match the id in the request body.", Success = false });
            }

            var existing = await _userRepository.GetByIdAsync(request.Id);
            if (existing == null)
            {
                return NotFound(new { Message = "User not found.", Success = false });
            }

            Group? exist = await _userRepository.FindUserExistInGroupAsync(request.Id);

            if (exist != null) 
            {        
                if (existing.RoleId != request.RoleId) 
                {
                    return UnprocessableEntity(new
                    {
                        Message = $"Update user role not allowed until the user is removed from the group '{exist.Name}'.",
                        Success = false
                    });
                }
            }

            bool emailChanged = !string.IsNullOrEmpty(request.Email) && request.Email != existing.Email;
            string newPassword = null;

            if (!string.IsNullOrEmpty(request.FirstName)) existing.FirstName = request.FirstName;
            if (!string.IsNullOrEmpty(request.LastName)) existing.LastName = request.LastName;
            if (!string.IsNullOrEmpty(request.Phone)) existing.Phone = request.Phone;

            if (emailChanged)
            {
                existing.Email = request.Email;

                newPassword = _passwordGenerator.GeneratePassword();
                existing.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            }

            if (request.RoleId.HasValue && request.RoleId != existing.RoleId)
            {
                var role = await _context.Roles.FindAsync(request.RoleId);
                if (role == null)
                {
                    return BadRequest(new { Message = "Invalid role selected.", Success = false });
                }

                existing.RoleId = role.Id;
            }

            await _userRepository.UpdateAsync(existing);

            if (emailChanged)
            {
                var verificationLink = _configuration["EmailSettings:Front-end"] + "login";

                string dynamicBody = $@"
                    <p>Hello {existing.FirstName},</p>
                    <p>Your email has been changed. Please use the following password to login:</p>
                    <p><strong>New Password:</strong> {newPassword}</p>
                    <p><a href='{verificationLink}'>Click here to login</a></p>";

                await _emailService.SendTemplatedEmailAsync(existing.Email, "Your Email Has Been Updated", dynamicBody);
            }

            return Ok(new { Message = "Info Updated Successfully", Success = true });
        }


        [Authorize(Policy = "Permission:profile.edit")]
        //[HttpPost("edit-profile")]
        [HttpPut("edit-profile")]
        public async Task<ActionResult<object>> UpdateProfile([FromBody] ProfileUpdateDTO request)
        {
            var userId = int.Parse(_userContextService.GetUserId());
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return NotFound(new { Message = "User not found.", Success = false });
            }

            var updatedFields = new Dictionary<string, object>();

            if (!string.IsNullOrEmpty(request.FirstName) && !string.IsNullOrEmpty(request.LastName))
            {
                user.FirstName = request.FirstName;
                user.LastName = request.LastName;
                updatedFields["Name"] = request.FirstName + request.LastName;
            }

            if (!string.IsNullOrEmpty(request.Phone))
            {
                user.Phone = request.Phone;
                updatedFields["phone"] = request.Phone;
            }

            await _userRepository.UpdateAsync(user);

            return Ok(new
            {
                Message = "Info updated successfully",
                Success = true,
                Updated = updatedFields
            });
        }


        [Authorize(Policy = "Permission:user.delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {

            var exists = await _userRepository.GetByIdAsync(id);
            if (exists == null)
            {
                return NotFound(new { Message = "requested user does not exist.", Success = false });
            }

            if (exists.Role.Name == "SYSTEM_ADMIN")
            {
                return BadRequest(new { Message = "Admin user cannot be deleted.", Success = false });
            }

            bool exist = await _userRepository.DeleteAsync(id);

            if(!exist)
                return BadRequest(new { Message = "User deletion failed, ticket is still open.", Success = true });

            return Ok(new { Message = "Your Account has been deleted Successfully", Success = true });
        }


        [Authorize(Policy = "Permission:user.create")]
        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterDTO request)
        {

            if (await _userRepository.GetByEmailAsync(request.Email) != null)
            {
                return Conflict(new { Message = "User with this email already exists" });
            }

            // Phone number validation: only digits, +, -, and spaces are allowed
            if (!string.IsNullOrEmpty(request.Phone) && !System.Text.RegularExpressions.Regex.IsMatch(request.Phone, @"^[0-9+\- ]{1,15}$"))
            {
                return BadRequest(new { Message = "Invalid Phone number." });
            }

            var roleName = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.RoleId);
            if (roleName == null)
                return BadRequest(new { Message = "Invalid RoleId provided." });

            var rawPassword = _passwordGenerator.GeneratePassword();
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(rawPassword);

            var user = new User
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Phone = request.Phone,
                CreatedAt = DateTimeOffset.UtcNow,
                RoleId = request.RoleId,
                //Role = roleName,
                Status = request.Status,
                PasswordHash = hashedPassword
            };
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var verificationLink = _configuration["EmailSettings:Front-end"] + "login";

                string dynamicBody = $@"
                  <p>Hello {request.FirstName},</p>
                  <p>Your account has been created successfully.</p>
                  <p><strong>Temporary Password:</strong> {rawPassword}</p>
                  <p><a href='{verificationLink}'>Click here to login</a></p>
                ";
                var result =  await _emailService.SendTemplatedEmailAsync(request.Email, "Welcome to Teknoloje Support Portal", dynamicBody);

                if (result.isSuccess)
                {
                    await transaction.CommitAsync();

                    return Ok(new { Message = "User registered and credentials sent via email" });
                }
                else
                {
                    await transaction.RollbackAsync();
                    await _auditLogger.LogAsync(AuditAction.Create, EntityType.User, isSuccess: false, details: result.message);
                    return BadRequest(new { Message = "User creation failed. Email could not be sent.", Error = result.message });
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                string dynamicBody = $@"
                  <p>Hello {request.FirstName},</p>
                  <p>Due to an error in system, we were unable to create your account. Please disregard previous email if you have received any.</p>";
                await _emailService.SendTemplatedEmailAsync(request.Email, "Welcome to Teknoloje Support Portal", dynamicBody);
                return StatusCode(500, new
                {
                    Message = "An error occurred while registering the user.",
                    Details = ex.InnerException?.Message ?? ex.Message
                });
            }
        }
    }
}