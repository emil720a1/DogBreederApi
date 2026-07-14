using System.ComponentModel.DataAnnotations;
using DogBreederApi.Application.DTOs;
using DogBreederApi.Application.Interfaces;
using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Exceptions;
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
        var breederId = GetBreederIdFromHeader();
        var result = await _litterAppService.PublishAsync(litterId, breederId, ct);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetLitters(
        [FromQuery] LitterStatus? status,
        [FromQuery][Range(1, int.MaxValue, ErrorMessage = "pageNumber must be at least 1.")] int pageNumber = 1,
        [FromQuery][Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")] int pageSize = 10,
        CancellationToken ct = default)
    {
        var breederId = GetBreederIdFromHeader();
        var result = await _litterAppService.GetLittersAsync(breederId, status, pageNumber, pageSize, ct);
        return Ok(result);
    }

    private Guid GetBreederIdFromHeader()
    {
        if (!Request.Headers.TryGetValue("X-Breeder-Id", out var headerValue)
            || !Guid.TryParse(headerValue, out var breederId))
        {
            throw new UnauthorizedException("Missing or invalid 'X-Breeder-Id' header. Must be a valid GUID.");
        }

        return breederId;
    }
}
