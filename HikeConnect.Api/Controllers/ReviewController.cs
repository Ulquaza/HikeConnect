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
    public class ReviewController : ControllerBase
    {
        private readonly IReviewService _reviewService;

        public ReviewController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        /// <summary>Оставить отзыв об инициаторе завершённого похода (Р2 2.2.3, Р4 4.4).</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
        {
            if (!User.TryGetUserId(out var authorId))
                return Unauthorized();

            var result = await _reviewService.CreateAsync(authorId, request, ct);
            return ToActionResult(result);
        }

        /// <summary>Репутация пользователя: средние оценки и отзывы о нём (Р2 U4).</summary>
        [HttpGet("user/{userId:guid}")]
        public async Task<IActionResult> GetByUser(Guid userId, CancellationToken ct)
        {
            var summary = await _reviewService.GetSummaryByUserAsync(userId, ct);
            return Ok(summary);
        }

        /// <summary>Отзывы, оставленные по конкретному походу (Р2 U4: расширяет T2 «Просмотр похода»).</summary>
        [HttpGet("trip/{tripId:guid}")]
        public async Task<IActionResult> GetByTrip(Guid tripId, CancellationToken ct)
        {
            var reviews = await _reviewService.GetByTripAsync(tripId, ct);
            return Ok(reviews);
        }

        /// <summary>Все отзывы для админской вкладки (Р2 F6).</summary>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var reviews = await _reviewService.GetAllAsync(ct);
            return Ok(reviews);
        }

        /// <summary>Редактирование отзыва доступно только администратору (Р2 F1, F6).</summary>
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateReviewRequest request, CancellationToken ct)
        {
            var result = await _reviewService.UpdateAsync(id, request, ct);
            return ToActionResult(result);
        }

        /// <summary>Удаление отзыва доступно только администратору (Р2 F1, F6).</summary>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var result = await _reviewService.DeleteAsync(id, ct);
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
