using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TeknolojeSP.DTO.AuthDTO;
using TeknolojeSP.DTO.UserDTO;
using TeknolojeSP.DTOs.AuthDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using static System.Net.Mime.MediaTypeNames;

namespace TeknolojeSP.Services {

    public interface IAuthService {
        Task<(string Token, string Message, UserDTO user)> LoginAsync(LoginDTO loginDto);
        Task<(bool Success, string Message)> LogoutAsync(ClaimsPrincipal user);
        Task<(bool Success, string Message)> ChangePasswordAsync(ChangePasswordDTO request, string userId);
        Task<(bool Success, string Message)> ForgotPasswordAsync(string email);
        Task<(bool Success, string Message)> ResetPasswordAsync(ResetPasswordDTO dto);
    }
    public class AuthService : IAuthService {
        private readonly IUserRepository _userRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly ITokenService _tokenService;
        private readonly ISessionRepository _sessionRepository;
        private readonly JWTSettingsDTO _jwtSettings;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuditLogger _auditLogger;
        private readonly IPasswordGenerator _passwordGenerator;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public AuthService( IUserRepository userRepository, IRolePermissionRepository rolePermissionRepository, ITokenService tokenService, ISessionRepository sessionRepository, IOptions<JWTSettingsDTO> jwtSettings, IHttpContextAccessor httpContextAccessor, IAuditLogger auditLogger, IPasswordGenerator passwordGenerator, IEmailService emailService, IConfiguration configuration) 
        {
            _userRepository = userRepository;
            _rolePermissionRepository = rolePermissionRepository;
            _tokenService = tokenService;
            _sessionRepository = sessionRepository;
            _jwtSettings = jwtSettings.Value;
            _httpContextAccessor = httpContextAccessor;
            _auditLogger = auditLogger;
            _passwordGenerator = passwordGenerator;
            _emailService = emailService;
            _configuration = configuration;
        }

        public async Task<(string Token, string Message, UserDTO user)> LoginAsync(LoginDTO request) 
        {

            var user = await _userRepository.GetByEmailAsync(request.Email);

            if(user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) {
                await _auditLogger.LogAsync(AuditAction.Login,
                                            EntityType.User, 
                                            details: $"Failed login attempt for email: {request.Email}", 
                                            isSuccess: false);
                return (null, "Invalid credentials", null);
            }

            var role = user.Role;
            var assignedPermissions = role.Permissions.Select(p => p.Name).ToList();

            var permissions = assignedPermissions.Contains("*")
                ? (await _rolePermissionRepository.GetAllPermissionsAsync()).Select(p => p.Name).ToList()
                : assignedPermissions;

            var lastSession = user.Sessions.Where(s => s.RevokedAt == null).OrderByDescending(s => s.CreatedAt).FirstOrDefault();
            var jti = Guid.NewGuid().ToString();

            var context = _httpContextAccessor.HttpContext;
            var session = new Session
            {
                UserId = user.Id,
                AccessTokenJti = jti,
                UserAgent = context?.Request.Headers["User-Agent"].ToString(),
                IpAddress = context?.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
                RevokedAt = null,
                IsRevoked = false
            };

            await _sessionRepository.AddAsync(session);

            var userDTO = new UserDTO   
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone,
                Role = role.Name,
                SessionId = session.Id,
                Jti=jti, 
                Permissions = permissions,
                CreatedAt = user.CreatedAt.ToUniversalTime().ToString("o"),
                //user.CreatedAt.HasValue ? DateTime.SpecifyKind(user.CreatedAt.Value, DateTimeKind.Utc).ToString("o") : null,
                LastLogin = user.Sessions.OrderByDescending(s => s.CreatedAt).FirstOrDefault() is { CreatedAt: DateTimeOffset lastLogin }? lastLogin.UtcDateTime.ToString("o") : null
            };

            var token = _tokenService.GenerateToken(userDTO);

            await _auditLogger.LogAsync(AuditAction.Login, EntityType.User, isSuccess: true, userDTO.Id, "Logged In Successfully", userDTO.Id, userDTO.SessionId);

            return (token, "login successful", userDTO);
        }

        public async Task<(bool Success, string Message)> LogoutAsync(ClaimsPrincipal user) {
            var jti = user.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
            var session = await _sessionRepository.GetByJtiAsync(jti);

            if (string.IsNullOrEmpty(jti))   
                return (false, "Invalid token: missing JTI.");

            if(session == null)
                return (false, "Session not found.");

            if (session.RevokedAt != null)
                return (true, "Session already logged out.");

            session.RevokedAt = DateTimeOffset.UtcNow;
            session.IsRevoked = true;
            await _sessionRepository.UpdateAsync(session);
            await _auditLogger.LogAsync(AuditAction.Logout, EntityType.User, isSuccess: true, session.UserId, details: $"Logout successful for session {session.Id}");

            return (true, "Logout successful.");
        }
        public async Task<(bool Success, string Message)> ChangePasswordAsync(ChangePasswordDTO request, string userId)
        {

            var user = await _userRepository.GetByIdAsync(int.Parse(userId));
            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                return (false, "Current Password Is Incorrect.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.ConfirmPassword);
            await _userRepository.UpdateAsync(user);

            return (true, "Password changed successfully");
        }

        public async Task<(bool Success, string Message)> ForgotPasswordAsync(string email)
        {
            try
            {
                var user = await _userRepository.GetByEmailAsync(email);
                if (user == null || user.DeletedAt != null)
                    return (false, "If the account exists, a reset link has been sent.");

                var token = Guid.NewGuid().ToString();
                var expires = DateTimeOffset.UtcNow.AddMinutes(30);

                await _userRepository.UpdateResetTokenAsync(user.Id, token, expires);

                var frontendUrl = _configuration["EmailSettings:Front-end"];
                var resetLink = $"{frontendUrl}reset-password?token={token}";
                //var resetLink = $"{_configuration["EmailSettings:Front-end"]}reset-password?token={token}";
                var body = $@"
                    <p>Hello {user.FirstName},</p>
                    <p>Click the link below to reset your password. This link expires in 30 minutes.</p>
                    <p><a href='{resetLink}'>Reset Password</a></p>";

                await _emailService.SendTemplatedEmailAsync(user.Email, "Reset Your Password", body);

                await _auditLogger.LogAsync(
                    AuditAction.PasswordReset, EntityType.User,
                    isSuccess: true, user.Id, "Password‑reset token issued");

                return (true, "If the account exists, a reset link has been sent.");
            }
            catch (Exception ex)
            {
                await _auditLogger.LogAsync(
                    AuditAction.PasswordReset, EntityType.User,
                    isSuccess: false, null, $"Exception: {ex.Message}");
                return (false, "An error occurred while processing the request.");
            }
        }   

        public async Task<(bool Success, string Message)> ResetPasswordAsync(ResetPasswordDTO dto)
        {
            var info = await _userRepository.GetByResetTokenAsync(dto.Token);

            if (info.UserId == null ||
                !info.ExpiresAt.HasValue ||
                info.ExpiresAt.Value < DateTimeOffset.UtcNow)
                return (false, "Invalid or expired token.");

            if (dto.NewPassword != dto.ConfirmPassword)
                return (false, "Password and Confirm Password do not match.");

            var hash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _userRepository.UpdatePasswordHashAsync(info.UserId.Value, hash);

            return (true, "Password has been reset successfully.");
        }
    }
}
