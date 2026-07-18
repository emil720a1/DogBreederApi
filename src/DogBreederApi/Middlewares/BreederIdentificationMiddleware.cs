using DogBreederApi.Infrastructure.Services;

namespace DogBreederApi.Middlewares;

public class BreederIdentificationMiddleware
{
    private readonly RequestDelegate _next;

    public BreederIdentificationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip non-API routes (Swagger, health checks, static files, etc.)
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Breeder-Id", out var headerValue)
            || !Guid.TryParse(headerValue, out var breederId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                "{\"error\":\"Missing or invalid 'X-Breeder-Id' header. Must be a valid GUID.\"}");
            return;
        }

        var breederContext = context.RequestServices.GetRequiredService<CurrentBreederContext>();
        breederContext.BreederId = breederId;

        await _next(context);
    }
}
