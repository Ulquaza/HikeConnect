using HikeConnect.Api.Extensions;
using HikeConnect.Core.Dtos;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HikeConnect.Api.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] string? search, CancellationToken ct)
        {
            var users = await _adminService.GetUsersAsync(search, ct);
            return Ok(users);
        }

        [HttpPatch("users/{id:guid}/role")]
        public async Task<IActionResult> SetRole(Guid id, [FromBody] SetUserRoleRequest request, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var actorId))
                return Unauthorized();

            var result = await _adminService.SetRoleAsync(actorId, id, request.Role, request.Assign, ct);
            return ToActionResult(result);
        }

        [HttpDelete("users/{id:guid}")]
        public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var actorId))
                return Unauthorized();

            var result = await _adminService.DeleteUserAsync(actorId, id, ct);
            if (!result.IsSuccess)
                return ToActionResult(result);

            return NoContent();
        }

        private IActionResult ToActionResult<T>(ServiceResult<T> result)
        {
            if (result.IsSuccess)
            {
                return result.Value is null
                    ? NotFound()
                    : Ok(result.Value);
            }

            return result.Error switch
            {
                ServiceError.NotFound => NotFound(),
                ServiceError.Forbidden => Forbid(),
                ServiceError.Conflict => Conflict(),
                ServiceError.BadRequest => BadRequest(),
                _ => BadRequest()
            };
        }
    }
}
