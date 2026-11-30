using HouseLedger.Server.StaticClasses;
using HouseLedger.Shared.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HouseLedger.Server.Controllers
{
    [ApiController]
    [Route(ApiRoutes.Admin)]
    public class AdminController : ControllerBase
    {
        private const string AdminRole = "Admin";
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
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
    }
}
