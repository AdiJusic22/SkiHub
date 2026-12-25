using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/catalog")]
[Authorize]
public sealed class CatalogController(CatalogService catalog) : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> Search([FromQuery] ProductSearch request) => Ok(await catalog.SearchAsync(request));

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var product = await catalog.GetAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost("products")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Create(ProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Naziv proizvoda je obavezan." });
        var (id, error) = await catalog.CreateAsync(request);
        return error is not null
            ? BadRequest(new { message = error })
            : CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpPut("products/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, ProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "Naziv proizvoda je obavezan." });
        var (found, error) = await catalog.UpdateAsync(id, request);
        return !found ? NotFound() : error is not null ? BadRequest(new { message = error }) : NoContent();
    }

    [HttpGet("{type:regex(^(categories|brands)$)}")]
    public async Task<IActionResult> Categories([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, [FromQuery, MaxLength(100)] string? search = null,
        [FromQuery, Range(1, int.MaxValue)] int? categoryId = null,
        [FromRoute] string type = "categories") => Ok(await catalog.LookupsAsync(type == "categories", categoryId, search, page, pageSize));

    [HttpPost("{type:regex(^(categories|brands)$)}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> CreateLookup(string type, LookupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "Naziv je obavezan." });
        if (type == "brands" && request.CategoryId.HasValue)
        {
            var (brandId, error) = await catalog.CreateBrandForCategoryAsync(request.Name, request.CategoryId.Value);
            return error is not null ? BadRequest(new { message = error }) : StatusCode(StatusCodes.Status201Created, new { id = brandId });
        }
        var id = await catalog.CreateLookupAsync(type == "categories", request.Name);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPut("{type:regex(^(categories|brands)$)}/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> UpdateLookup(string type, int id, LookupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "Naziv je obavezan." });
        return await catalog.UpdateLookupAsync(type == "categories", id, request.Name) ? NoContent() : NotFound();
    }

    [HttpDelete("{type:regex(^(categories|brands)$)}/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> DeleteLookup(string type, int id)
    {
        var (found, inUse) = await catalog.DeleteLookupAsync(type == "categories", id);
        return !found ? NotFound() : inUse ? Conflict(new { message = "Zapis se koristi na proizvodima i ne može se obrisati." }) : NoContent();
    }
}
