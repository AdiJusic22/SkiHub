using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SkiHub.Api.Data;
using SkiHub.Api.SkiPasses;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/ski-passes")]
[Authorize]
public sealed class SkiPassesController(SkiPassService skiPasses, SkiPassReservationService reservations) : ControllerBase
{
    [HttpGet("resorts")]
    public async Task<IActionResult> Resorts() => Ok(new { items = await skiPasses.ResortsAsync() });

    [HttpGet("types")]
    public async Task<IActionResult> Types() => Ok(new
    {
        items = await skiPasses.TypesAsync(activeOnly: !User.IsInRole(RoleNames.Admin))
    });

    [HttpGet("types/{id:int}")]
    public async Task<IActionResult> Type(int id)
    {
        var type = await skiPasses.TypeAsync(id, activeOnly: !User.IsInRole(RoleNames.Admin));
        return type is null ? NotFound() : Ok(type);
    }

    [HttpPost("types")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> CreateType(SaveSkiPassTypeRequest request)
    {
        var (_, typeId, error) = await skiPasses.SaveTypeAsync(null, request);
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Type), new { id = typeId }, new { id = typeId });
    }

    [HttpPut("types/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> UpdateType(int id, SaveSkiPassTypeRequest request)
    {
        var (found, _, error) = await skiPasses.SaveTypeAsync(id, request);
        return !found ? NotFound() : error is not null ? BadRequest(new { message = error }) : NoContent();
    }

    [HttpGet("availability")]
    public async Task<IActionResult> Availability([FromQuery] int typeId, [FromQuery] DateOnly startDate)
    {
        var (days, error) = await reservations.AvailabilityAsync(typeId, startDate);
        return error is not null ? BadRequest(new { message = error }) : Ok(new { items = days });
    }

    [HttpPost("reservations")]
    [Authorize(Roles = RoleNames.Customer)]
    public async Task<IActionResult> CreateReservation(CreateSkiPassReservationRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (reservation, error) = await reservations.CreateAsync(userId, request);
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Reservation), new { id = reservation!.Id }, reservation);
    }

    [HttpPost("reservations/admin")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> CreateReservationForCustomer(CreateAdminSkiPassReservationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerEmail) || request.CustomerEmail.Length > 256)
            return BadRequest(new { message = "Unesite ispravnu e-mail adresu kupca." });
        var (reservation, error) = await reservations.CreateForCustomerAsync(request.CustomerEmail,
            new CreateSkiPassReservationRequest(request.TypeId, request.StartDate, request.Quantity));
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Reservation), new { id = reservation!.Id }, reservation);
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> ReservationList([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new { message = "Neispravna stranica ili veličina stranice." });
        var isAdmin = User.IsInRole(RoleNames.Admin);
        int? userId = isAdmin ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (items, total) = await reservations.ListAsync(userId, page, pageSize);
        return Ok(new { items, totalCount = total, page, pageSize });
    }

    [HttpPut("reservations/{id:int}/cancel")]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        int? ownerId = isAdmin ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (found, error) = await reservations.CancelAsync(id, ownerId);
        return !found ? NotFound() : error is not null ? Conflict(new { message = error }) : NoContent();
    }

    [HttpGet("reservations/{id:int}")]
    public async Task<IActionResult> Reservation(int id)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        int? userId = isAdmin ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var reservation = await reservations.GetAsync(id, userId);
        return reservation is null ? NotFound() : Ok(reservation);
    }

    [HttpPost("validate")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.TicketOperator)]
    public async Task<IActionResult> ValidateQr([FromBody] ValidateSkiPassQrRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.QrCode) || request.QrCode.Length > 80)
            return BadRequest(new { message = "Pošaljite QR kod karte." });
        var operatorUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await reservations.ValidateQrAsync(request.QrCode.Trim(), operatorUserId);
        return result.Accepted ? Ok(result) : Conflict(result);
    }
}
