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

    [HttpGet("categories")]
    public async Task<IActionResult> Categories([FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20) => Ok(await catalog.CategoriesAsync(page, pageSize));
}
