using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/catalog/products/{productId:int}/photo")]
[Authorize]
public sealed class ProductPhotosController(ProductPhotoService photos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int productId)
    {
        var photo = await photos.GetAsync(productId);
        return photo is null ? NotFound() : File(photo.Value.Data, photo.Value.ContentType);
    }

    [HttpPut]
    [Authorize(Roles = RoleNames.Admin)]
    [RequestSizeLimit(ProductPhotoService.MaxBytes)]
    public async Task<IActionResult> Put(int productId)
    {
        if (Request.ContentLength is null or 0 or > ProductPhotoService.MaxBytes)
            return BadRequest(new { message = "Odaberite PNG ili JPEG sliku veličine do 2 MB." });
        using var stream = new MemoryStream();
        await Request.Body.CopyToAsync(stream);
        var (found, error) = await photos.SaveAsync(productId, stream.ToArray(), Request.ContentType);
        return !found ? NotFound() : error is not null ? BadRequest(new { message = error }) : NoContent();
    }
}
