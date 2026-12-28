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
public sealed class RentalsController(RentalService rentals, RentalInventoryService inventory) : ControllerBase
{
    [HttpGet("shops")]
    public async Task<IActionResult> Shops() => Ok(new { items = await inventory.ShopsAsync() });

    [HttpGet("variants")]
    public async Task<IActionResult> RentalVariants([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 100, [FromQuery, MaxLength(100)] string? search = null)
        => Ok(await inventory.VariantsAsync(page, pageSize, search));

    [HttpPost("shops")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> CreateShop(CreateRentalShopRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResortName) || request.ResortName.Length > 160 ||
            string.IsNullOrWhiteSpace(request.ShopName) || request.ShopName.Length > 160)
            return BadRequest(new { message = "Nazivi skijališta i poslovnice su obavezni i mogu imati do 160 znakova." });
        var (shop, error) = await inventory.CreateShopAsync(request);
        return error is not null ? Conflict(new { message = error }) : Created("/api/rentals/shops", shop);
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, [FromQuery, Range(1, int.MaxValue)] int? shopId = null,
        [FromQuery, MaxLength(100)] string? search = null) => Ok(await inventory.UnitsAsync(page, pageSize, shopId, search));

    [HttpGet("inventory/{id:int}/history")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> UnitHistory(int id, [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        var history = await inventory.HistoryAsync(id, page, pageSize);
        return history is null ? NotFound() : Ok(history);
    }

    [HttpPost("inventory")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> CreateUnit(CreateRentalUnitRequest request)
    {
        if (request.VariantId <= 0 || request.ShopId <= 0) return BadRequest(new { message = "Odaberite varijantu proizvoda i poslovnicu." });
        var (unit, error) = await inventory.CreateUnitAsync(request);
        return error is not null ? Conflict(new { message = error }) : Created("/api/rentals/inventory", unit);
    }

    [HttpPut("inventory/{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> SetUnitStatus(int id, ChangeEquipmentStatusRequest request)
    {
        var actorUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (found, error) = await inventory.SetUnitStatusAsync(id, request.Status, request.Note ?? "", actorUserId);
        return !found ? NotFound() : error is not null ? Conflict(new { message = error }) : NoContent();
    }

    [HttpGet("availability")]
    public async Task<IActionResult> Availability([FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate,
        [FromQuery, Range(1, int.MaxValue)] int? shopId = null)
    {
        if (endDate < startDate) return BadRequest(new { message = "Datum završetka mora biti isti ili nakon početnog datuma." });
        return Ok(new { items = await rentals.AvailableAsync(startDate, endDate, shopId) });
    }

    [HttpPost("reservations")]
    [Authorize(Roles = RoleNames.Customer)]
    public async Task<IActionResult> Create(CreateRentalRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (reservation, error) = await rentals.CreateAsync(userId, request);
        return error is not null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(Get), new { id = reservation!.Id }, reservation);
    }

    [HttpPost("reservations/admin")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.RentalEmployee)]
    public async Task<IActionResult> CreateForCustomer(CreateAdminRentalReservationRequest request)
    {
        if (request.VariantId <= 0 || request.ShopId <= 0)
            return BadRequest(new { message = "Odaberite opremu i poslovnicu." });
        var createRequest = new CreateRentalRequest(request.VariantId, request.ShopId,
            request.StartDate, request.EndDate, request.Quantity);
        var (reservation, error) = await rentals.CreateForCustomerAsync(request.CustomerEmail, createRequest);
        return error is not null ? BadRequest(new { message = error }) :
            CreatedAtAction(nameof(Get), new { id = reservation!.Id }, reservation);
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
        var actorUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var returnRequest = request.Status == RentalStatus.Returned
            ? new RentalReturnRequest(request.Condition ?? (RentalReturnCondition)0, request.Notes ?? "", request.LateFee ?? 0)
            : null;
        var (found, error) = await rentals.SetStatusAsync(id, request.Status, actorUserId, returnRequest);
        return !found ? NotFound() : error is not null ? Conflict(new { message = error }) : NoContent();
    }
}

public sealed class CreateAdminRentalReservationRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    [System.ComponentModel.DataAnnotations.MaxLength(256)]
    public string CustomerEmail { get; set; } = "";
    public int VariantId { get; set; }
    public int ShopId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int Quantity { get; set; }
}

public sealed class ChangeRentalStatusRequest
{
    public RentalStatus Status { get; set; }
    public RentalReturnCondition? Condition { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? LateFee { get; set; }
}
public sealed class ChangeEquipmentStatusRequest
{
    public EquipmentStatus Status { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
}
