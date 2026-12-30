using FoodCaoLanh.Api.Extensions;
using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCaoLanh.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
[Tags("Restaurants")]
public sealed class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurants;
    private readonly IOrderService _orders;

    public RestaurantsController(IRestaurantService restaurants, IOrderService orders)
    {
        _restaurants = restaurants;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> ListPublic([FromQuery] string? category, [FromQuery] string? search, [FromQuery] double? lat, [FromQuery] double? lng, CancellationToken ct) =>
        Ok(await _restaurants.ListPublicAsync(category, search, lat, lng, ct));

    /// <summary>Danh sách quán ăn có phân trang (Chủ đề 7: Validation và phân trang).</summary>
    [HttpGet("paged")]
    [ProducesResponseType(typeof(PagedResult<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPublicPaged(
        [FromQuery] string? category,
        [FromQuery] string? search,
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default) =>
        Ok(await _restaurants.ListPublicPagedAsync(category, search, lat, lng, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPublicDetail(Guid id, CancellationToken ct) =>
        Ok(await _restaurants.GetPublicDetailAsync(id, ct));

    [HttpGet("me")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> ListOwned(CancellationToken ct) =>
        Ok(await _restaurants.ListOwnedAsync(User.GetUserId(), ct));

    [HttpPut("me")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> UpdateProfile([FromQuery] Guid? restaurantId, [FromBody] UpdateRestaurantRequest req, CancellationToken ct) =>
        Ok(await _restaurants.UpdateProfileAsync(User.GetUserId(), restaurantId, req, ct));

    [HttpPatch("me/accepting")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> ToggleAccepting([FromQuery] Guid? restaurantId, [FromBody] ToggleAcceptingRequest req, CancellationToken ct) =>
        Ok(await _restaurants.ToggleAcceptingAsync(User.GetUserId(), restaurantId, req.IsAccepting, ct));

    [HttpPost("me/categories")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> AddCategory([FromQuery] Guid? restaurantId, [FromBody] CategoryRequest req, CancellationToken ct) =>
        Ok(await _restaurants.AddCategoryAsync(User.GetUserId(), restaurantId, req.Name, ct));

    [HttpPost("me/items")]
    [Authorize(Policy = "RestaurantOnly")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddItem([FromQuery] Guid? restaurantId, [FromBody] MenuItemRequest req, CancellationToken ct)
    {
        var created = await _restaurants.AddItemAsync(User.GetUserId(), restaurantId, req, ct);
        var id = created.GetType().GetProperty("Id")?.GetValue(created);
        return Created($"/api/restaurants/me/items/{id}", created);
    }

    [HttpPut("me/items/{id:guid}")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] MenuItemRequest req, CancellationToken ct) =>
        Ok(await _restaurants.UpdateItemAsync(User.GetUserId(), id, req, ct));

    [HttpDelete("me/items/{id:guid}")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> DeleteItem(Guid id, CancellationToken ct)
    {
        await _restaurants.DeleteItemAsync(User.GetUserId(), id, ct);
        return NoContent();
    }

    [HttpPatch("me/items/{id:guid}/availability")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> ToggleAvailability(Guid id, [FromBody] ToggleAvailabilityRequest req, CancellationToken ct) =>
        Ok(await _restaurants.ToggleItemAvailabilityAsync(User.GetUserId(), id, req.IsAvailable, ct));

    [HttpGet("me/orders")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> ListOwnedOrders([FromQuery] Guid? restaurantId, CancellationToken ct) =>
        Ok(await _orders.ListForRestaurantAsync(User.GetUserId(), restaurantId, ct));

    [HttpGet("me/statistics")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> GetStatistics([FromQuery] Guid? restaurantId, [FromQuery] string? period, CancellationToken ct) =>
        Ok(await _restaurants.GetStatisticsAsync(User.GetUserId(), restaurantId, period ?? "all", ct));

    /// <summary>Chức năng mở rộng MR2: Phân tích doanh thu các quán sở hữu bằng Dapper Raw SQL.</summary>
    [HttpGet("me/analytics")]
    [Authorize(Policy = "RestaurantOnly")]
    [ProducesResponseType(typeof(IReadOnlyList<RestaurantRevenueRowDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnalytics([FromQuery] Guid? restaurantId, CancellationToken ct) =>
        Ok(await _restaurants.GetAnalyticsAsync(User.GetUserId(), restaurantId, ct));

    [HttpPost("me/reviews/{reviewId:guid}/reply")]
    [Authorize(Policy = "RestaurantOnly")]
    public async Task<IActionResult> ReplyReview(Guid reviewId, [FromBody] ReplyReviewRequest req, CancellationToken ct) =>
        Ok(await _restaurants.ReplyReviewAsync(User.GetUserId(), reviewId, req.Reply, ct));
}
