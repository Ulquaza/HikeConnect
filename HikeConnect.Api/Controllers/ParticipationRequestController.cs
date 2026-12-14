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
    public class ParticipationRequestController : ControllerBase
    {
        private readonly IParticipationRequestService _participationRequestService;

        public ParticipationRequestController(IParticipationRequestService participationRequestService)
        {
            _participationRequestService = participationRequestService;
        }

        [HttpPost("{tripId:guid}")]
        public async Task<IActionResult> Create(Guid tripId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var request = await _participationRequestService.CreateAsync(tripId, userId, ct);
            return request is null
                ? BadRequest()
                : Ok(request);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
            {
                return Unauthorized();
            }

            var request = await _participationRequestService.GetByIdAsync(id, callerId, User.IsInRole("Admin"), ct);
            return request is null
                ? NotFound()
                : Ok(request);
        }

        /// <summary>
        /// Заявки похода: инициатору — все кандидаты с совместимостью, остальным — принятые участники и своя заявка.
        /// </summary>
        [HttpGet("trip/{tripId:guid}")]
        public async Task<IActionResult> GetByTripId(Guid tripId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
            {
                return Unauthorized();
            }

            var requests = await _participationRequestService.GetByTripIdAsync(tripId, callerId, ct);
            return Ok(requests);
        }

        [HttpGet("user/{userId:guid}")]
        public async Task<IActionResult> GetByUserId(Guid userId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var callerId))
            {
                return Unauthorized();
            }

            // Свои заявки доступны пользователю, чужие — только администратору (Р2 F1).
            if (userId != callerId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var requests = await _participationRequestService.GetByUserIdAsync(userId, ct);
            return Ok(requests);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{requestId:guid}")]
        public async Task<IActionResult> Delete(Guid requestId, CancellationToken ct)
        {
            await _participationRequestService.DeleteAsync(requestId, ct);
            return NoContent();
        }

        [HttpPatch("{requestId:guid}/approve")]
        public async Task<IActionResult> Approve(Guid requestId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var organizerId))
            {
                return Unauthorized();
            }

            var result = await _participationRequestService.ApproveAsync(requestId, organizerId, ct);
            return ToActionResult(result);
        }

        [HttpPatch("{requestId:guid}/reject")]
        public async Task<IActionResult> Reject(Guid requestId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var organizerId))
            {
                return Unauthorized();
            }

            var result = await _participationRequestService.RejectAsync(requestId, organizerId, ct);
            return ToActionResult(result);
        }

        [HttpPatch("{requestId:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid requestId, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var result = await _participationRequestService.CancelAsync(requestId, userId, ct);
            return ToActionResult(result);
        }

        private IActionResult ToActionResult(ServiceResult<ParticipationRequestDto> result)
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
                _ => BadRequest()
            };
        }
    }
}
