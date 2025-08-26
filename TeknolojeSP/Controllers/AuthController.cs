using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using TeknolojeSP.DTO.AuthDTO;
using TeknolojeSP.DTO.UserDTO;
using TeknolojeSP.DTOs.AuthDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly IUserRepository _userRepository;
        private readonly ISessionRepository _sessionRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IUserContextService _userContextService;
        private readonly IAuthService _authService;
        private readonly JWTSettingsDTO _jwtSettings;

        public AuthController(
            AppDbContext context,
            ITokenService tokenService,
            IUserRepository userRepository,
            IUserContextService userContextService,
            ISessionRepository sessionRepository,
            IRolePermissionRepository rolePermissionRepository,
            IOptions<JWTSettingsDTO> jwtSettings,
            IAuthService authService
            )
        {
            _tokenService = tokenService;
            _userRepository = userRepository;
            _userContextService = userContextService;
            _sessionRepository = sessionRepository;
            _jwtSettings = jwtSettings.Value;
            _rolePermissionRepository = rolePermissionRepository;
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO request)
        {
            var (token, message, user) = await _authService.LoginAsync(request);

            if(string.IsNullOrEmpty(token)) 
                return Unauthorized(new { Message = message });

            return Ok(new { Token = token, Message = message, User = user });
        }

        [Authorize]
        [HttpPost("logout")]

        public async Task<IActionResult> Logout()
        {
            var (success, message) = await _authService.LogoutAsync(User);

            if(!success)
                return BadRequest(new { Message = message });

            return Ok(new { Message = message });
        }


        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO request)
        {
            var result = await _authService.ChangePasswordAsync(request, _userContextService.GetUserId());
            if (!result.Success)
                return BadRequest(new { result.Message, result.Success });

            return Ok(new { result.Message, result.Success });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO request)
        {
            var (success, message) = await _authService.ForgotPasswordAsync(request.Email);
            if (!success)
                return NotFound(new { Message = message });

            return Ok(new { Message = message });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
        {
            var (success, message) = await _authService.ResetPasswordAsync(dto);
            if (!success)
                return BadRequest(new { Message = message });

            return Ok(new { Message = message });
        }
    }
}
