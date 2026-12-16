using HikeConnect.Api.Extensions;
using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HikeConnect.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TripController : ControllerBase
    {
        private readonly ITripService _tripService;

        public TripController(ITripService tripService)
        {
            _tripService = tripService;
        }

        /// <summary>Каталог походов: доступен и гостю (витрина без деталей, Р3 1.3).</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var trips = await _tripService.GetAllAsync(ct);
            return Ok(trips.Select(TripDto.From).ToList());
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var trip = await _tripService.GetByIdAsync(id, ct);
            return trip is null
                ? NotFound()
                : Ok(TripDto.From(trip));
        }

        /// <summary>История завершённых походов пользователя с оценкой организатора (Р1 3.2, Р2 U4).</summary>
        [Authorize]
        [HttpGet("history/{userId:guid}")]
        public async Task<IActionResult> GetHistory(Guid userId, CancellationToken ct)
        {
            var history = await _tripService.GetHistoryAsync(userId, ct);
            return Ok(history);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTripRequest request, CancellationToken ct)        {
            if (!User.TryGetUserId(out var authorId))
                return Unauthorized();

            var createdTrip = await _tripService.CreateAsync(request, authorId, ct);
            return createdTrip is null
                ? BadRequest()
                : Ok(TripDto.From(createdTrip));
        }

        /// <summary>Правка похода: только свои поля и только до даты начала (Р7 3.2).</summary>
        [Authorize]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTripRequest request, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var authorId))
                return Unauthorized();

            var result = await _tripService.UpdateAsync(id, request, authorId, ct);
            return ToActionResult(result);
        }

        /// <summary>Удаление похода организатором запрещено (Р2 F1/F3, Р1 4.6); управление походами — у Admin (Р1 2.3).</summary>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            return await _tripService.DeleteAsync(id, ct)
                ? NoContent()
                : NotFound();
        }

        [Authorize]
        [HttpPatch("{id:guid}/publish")]
        public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var authorId))
                return Unauthorized();

            var result = await _tripService.PublishAsync(id, authorId, User.IsInRole("Admin"), ct);
            return ToActionResult(result);
        }

        [Authorize]
        [HttpPatch("{id:guid}/unpublish")]
        public async Task<IActionResult> Unpublish(Guid id, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var authorId))
                return Unauthorized();

            var result = await _tripService.UnpublishAsync(id, authorId, User.IsInRole("Admin"), ct);
            return ToActionResult(result);
        }

        private IActionResult ToActionResult(ServiceResult<Trip> result)
        {
            if (result.IsSuccess)
            {
                return result.Value is null
                    ? NotFound()
                    : Ok(TripDto.From(result.Value));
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
