using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Data;
using SkiHub.Api.SkiPasses;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/ski-passes")]
[Authorize]
public sealed class SkiPassesController(SkiPassService skiPasses) : ControllerBase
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
}
