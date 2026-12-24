using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Data;
using SkiHub.Api.Orders;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public sealed class OrdersController(OrderService orders) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = RoleNames.Customer)]
    public async Task<IActionResult> Place(PlaceOrderRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (order, error) = await orders.PlaceAsync(userId, request);
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Get), new { id = order!.Id }, order);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        int? userId = isAdmin ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await orders.ListAsync(userId, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var order = await orders.GetAsync(id);
        if (order is null) return NotFound();
        if (!User.IsInRole(RoleNames.Admin))
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            order = await orders.GetAsync(id, userId);
            if (order is null) return NotFound();
        }
        return Ok(order);
    }

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> SetStatus(int id, ChangeOrderStatusRequest request)
    {
        var (found, error) = await orders.SetStatusAsync(id, request.Status);
        return !found ? NotFound() : error is not null ? BadRequest(new { message = error }) : NoContent();
    }
}

public sealed class ChangeOrderStatusRequest { public OrderStatus Status { get; set; } }
