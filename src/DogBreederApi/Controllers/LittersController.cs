using System.ComponentModel.DataAnnotations;
using DogBreederApi.Application.DTOs;
using DogBreederApi.Application.Interfaces;
using DogBreederApi.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DogBreederApi.Controllers;

[ApiController]
[Route("api/litters")]
public class LittersController : ControllerBase
{
    private readonly ILitterAppService _litterAppService;

    public LittersController(ILitterAppService litterAppService)
    {
        _litterAppService = litterAppService;
    }

    [HttpPost("{litterId:guid}/publish")]
    public async Task<IActionResult> Publish(Guid litterId, CancellationToken ct)
    {
        var result = await _litterAppService.PublishAsync(litterId, ct);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetLitters(
        [FromQuery] LitterStatus? status,
        [FromQuery][Range(1, int.MaxValue, ErrorMessage = "pageNumber must be at least 1.")] int pageNumber = 1,
        [FromQuery][Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")] int pageSize = 10,
        CancellationToken ct = default)
    {
        var result = await _litterAppService.GetLittersAsync(status, pageNumber, pageSize, ct);
        return Ok(result);
    }
}
