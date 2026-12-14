using HouseLedger.Server.StaticClasses;
using HouseLedger.Server.Token_Sesion_Service;
using HouseLedger.Shared.DTO.User;
using HouseLedger.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseLedger.Server.Controllers
{
    [ApiController]
    [Route(ApiRoutes.Admin)]
    public class AdminController : ControllerBase
    {
        private const string AdminRole = "Admin";
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly ISessionService _sessionService;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager,
            ISessionService sessionService,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _sessionService = sessionService;
            _environment = environment;
        }

        [Authorize(Roles = AdminRole)]
        [HttpGet("sessions", Name = "GetActiveSessions")]
        public async Task<ActionResult<List<ActiveSessionDto>>> GetActiveSessions([FromQuery] string? search)
        {
            var result = await _sessionService.GetActiveSessions();
            if (!result.Success || result.Data is null)
            {
                return BadRequest(result.Message);
            }

            var userIds = result.Data.Select(session => session.UserId).Distinct().ToList();
            var users = await _userManager.Users
                .Where(user => userIds.Contains(user.Id))
                .Select(user => new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.DisplayName
                })
                .ToListAsync();
            var usersById = users.ToDictionary(user => user.Id);

            var sessions = result.Data.Select(session =>
            {
                usersById.TryGetValue(session.UserId, out var user);
                return new ActiveSessionDto
                {
                    SessionId = session.Id,
                    UserId = session.UserId,
                    UserName = user?.UserName,
                    Email = user?.Email,
                    DisplayName = user?.DisplayName,
                    CreatedAtUtc = session.CreatedAtUtc,
                    LastActivityAtUtc = session.LastActivityAtUtc,
                    ExpiresAtUtc = session.ExpiresAtUtc
                };
            });

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                sessions = sessions.Where(session =>
                    Contains(session.SessionId.ToString(), term) ||
                    Contains(session.UserId.ToString(), term) ||
                    Contains(session.UserName, term) ||
                    Contains(session.Email, term) ||
                    Contains(session.DisplayName, term));
            }

            return Ok(sessions.ToList());
        }

        [Authorize(Roles = AdminRole)]
        [HttpDelete("sessions/{sessionId:guid}", Name = "EndActiveSession")]
        public async Task<IActionResult> EndSession(Guid sessionId)
        {
            var result = await _sessionService.RevokeSession(sessionId);
            if (!result.Success)
            {
                return NotFound(result.Message);
            }

            return NoContent();
        }

        [HttpPost("{userId:guid}/role/admin", Name = "AssignAdminRole")]
        public async Task<IActionResult> AssignAdminRole(Guid userId)
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                return NotFound("User not found.");
            }

            if (!await _roleManager.RoleExistsAsync(AdminRole))
            {
                var createRoleResult = await _roleManager.CreateAsync(new IdentityRole<Guid>(AdminRole));
                if (!createRoleResult.Succeeded && !await _roleManager.RoleExistsAsync(AdminRole))
                {
                    return BadRequest(createRoleResult.Errors.Select(error => error.Description));
                }
            }

            if (await _userManager.IsInRoleAsync(user, AdminRole))
            {
                return NoContent();
            }

            var result = await _userManager.AddToRoleAsync(user, AdminRole);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors.Select(error => error.Description));
            }

            return Ok(new { userId, role = AdminRole });
        }

        private static bool Contains(string? value, string term)
        {
            return value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
        }
    }
}
