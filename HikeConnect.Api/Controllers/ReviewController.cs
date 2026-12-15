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

        private IActionResult ToActionResult(ServiceResult<ReviewDto> result)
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
