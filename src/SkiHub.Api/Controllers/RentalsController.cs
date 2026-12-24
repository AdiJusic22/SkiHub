using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Data;
using SkiHub.Api.Rentals;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/rentals")]
[Authorize]
public sealed class RentalsController(RentalService rentals) : ControllerBase
{
    [HttpGet("availability")]
    public async Task<IActionResult> Availability([FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate,
        [FromQuery, Range(1, int.MaxValue)] int? shopId = null)
    {
        if (endDate < startDate) return BadRequest(new { message = "Datum završetka mora biti isti ili nakon početnog datuma." });
        return Ok(await rentals.AvailableAsync(startDate, endDate, shopId));
    }

    [HttpPost("reservations")]
    [Authorize(Roles = RoleNames.Customer)]
    public async Task<IActionResult> Create(CreateRentalRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (reservation, error) = await rentals.CreateAsync(userId, request);
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Get), new { id = reservation!.Id }, reservation);
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> List([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        var admin = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.RentalEmployee);
        int? userId = admin ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await rentals.ListAsync(userId, page, pageSize));
    }

    [HttpGet("reservations/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var reservation = await rentals.GetAsync(id);
        if (reservation is null || (!User.IsInRole(RoleNames.Admin) && !User.IsInRole(RoleNames.RentalEmployee) &&
            reservation.UserId != int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))) return NotFound();
        return Ok(reservation);
    }

    [HttpPut("reservations/{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> SetStatus(int id, ChangeRentalStatusRequest request)
    {
        if (!Enum.IsDefined(request.Status)) return BadRequest(new { message = "Nepoznat status rezervacije." });
        var (found, error) = await rentals.SetStatusAsync(id, request.Status);
        return !found ? NotFound() : error is not null ? Conflict(new { message = error }) : NoContent();
    }
}

public sealed class ChangeRentalStatusRequest { public RentalStatus Status { get; set; } }
