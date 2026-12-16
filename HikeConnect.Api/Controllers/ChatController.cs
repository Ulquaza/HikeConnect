using HikeConnect.Api.Extensions;
using HikeConnect.Core.Dtos;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HikeConnect.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
        }

        /// <summary>Диалог инициатора похода с кандидатом (Р2 L2 шаг 4, Р1 3.2).</summary>
        [HttpGet("{tripId:guid}/messages/{interlocutorId:guid}")]
        public async Task<IActionResult> GetThread(Guid tripId, Guid interlocutorId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
                return Unauthorized();

            var result = await _chatService.GetThreadAsync(tripId, callerId, interlocutorId, ct);
            return ToActionResult(result);
        }

        [HttpPost("{tripId:guid}/messages")]
        public async Task<IActionResult> Send(Guid tripId, [FromBody] SendMessageRequest request, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
                return Unauthorized();

            var result = await _chatService.SendAsync(tripId, callerId, request, ct);
            return ToActionResult(result);
        }

        /// <summary>Непрочитанные сообщения текущего пользователя по походам (для счётчиков в интерфейсе).</summary>
        [HttpGet("{tripId:guid}/unread")]
        public async Task<IActionResult> GetUnread(Guid tripId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
                return Unauthorized();

            var unread = await _chatService.GetUnreadForTripAsync(tripId, callerId, ct);
            return Ok(unread);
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
