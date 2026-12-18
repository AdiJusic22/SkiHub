using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/catalog")]
[Authorize]
public sealed class VariantsController(VariantService variants) : ControllerBase
{
    [HttpGet("products/{productId:int}/variants")]
    public async Task<IActionResult> List(int productId, [FromQuery, MaxLength(100)] string? search = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        var result = await variants.ListAsync(productId, search, page, pageSize);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("products/{productId:int}/variants")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Create(int productId, VariantRequest request) => await Save(productId, null, request);

    [HttpPut("products/{productId:int}/variants/{variantId:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int productId, int variantId, VariantRequest request) => await Save(productId, variantId, request);

    private async Task<IActionResult> Save(int productId, int? variantId, VariantRequest request)
    {
        var (found, id, error) = await variants.SaveAsync(productId, variantId, request);
        if (!found) return NotFound();
        if (error is not null) return BadRequest(new { message = error });
        return variantId.HasValue ? NoContent() : StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpGet("sizes")]
    public async Task<IActionResult> Sizes([FromQuery, MaxLength(100)] string? search = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20)
        => Ok(await variants.SizesAsync(search, page, pageSize));

    [HttpPost("sizes")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> CreateSize(LookupRequest request) => await SaveSize(null, request);

    [HttpPut("sizes/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> UpdateSize(int id, LookupRequest request) => await SaveSize(id, request);

    private async Task<IActionResult> SaveSize(int? id, LookupRequest request)
    {
        var (found, savedId, error) = await variants.SaveSizeAsync(id, request.Name);
        if (!found) return NotFound();
        if (error is not null) return BadRequest(new { message = error });
        return id.HasValue ? NoContent() : StatusCode(StatusCodes.Status201Created, new { id = savedId });
    }

    [HttpDelete("sizes/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> DeleteSize(int id)
    {
        var (found, inUse) = await variants.DeleteSizeAsync(id);
        return !found ? NotFound() : inUse ? Conflict(new { message = "Veličina se koristi i ne može se obrisati." }) : NoContent();
    }
}
