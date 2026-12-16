using HikeConnect.Api.Extensions;
using HikeConnect.Core.Dtos;
using HikeConnect.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HikeConnect.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        /// <summary>In-app уведомления текущего пользователя, от новых к старым (Р2 F7).</summary>
        [HttpGet]
        public async Task<IActionResult> GetMine(CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
                return Unauthorized();

            var notifications = await _notificationService.GetForUserAsync(userId, 50, ct);
            return Ok(notifications);
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount(CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
                return Unauthorized();

            var count = await _notificationService.GetUnreadCountAsync(userId, ct);
            return Ok(new NotificationUnreadCountDto { Count = count });
        }

        [HttpPatch("{id:guid}/read")]
        public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
                return Unauthorized();

            var found = await _notificationService.MarkAsReadAsync(id, userId, ct);
            return found ? NoContent() : NotFound();
        }

        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
                return Unauthorized();

            await _notificationService.MarkAllAsReadAsync(userId, ct);
            return NoContent();
        }
    }
}
