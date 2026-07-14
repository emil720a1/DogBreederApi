using System.Net;
using System.Text.Json;
using DogBreederApi.Domain.Exceptions;

namespace DogBreederApi.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        var responseModel = new { error = exception.Message };

        switch (exception)
        {
            case DomainException _:
                statusCode = (int)HttpStatusCode.BadRequest;
                _logger.LogWarning(exception, "Domain validation failed: {Message}", exception.Message);
                break;

            case NotFoundException _:
                statusCode = (int)HttpStatusCode.NotFound;
                _logger.LogWarning(exception, "Resource not found: {Message}", exception.Message);
                break;

            case ForbiddenException _:
                statusCode = (int)HttpStatusCode.Forbidden;
                _logger.LogWarning(exception, "Access forbidden: {Message}", exception.Message);
                break;

            case UnauthorizedException _:
                statusCode = (int)HttpStatusCode.Unauthorized;
                _logger.LogWarning(exception, "Unauthorized access: {Message}", exception.Message);
                break;

            default:
                statusCode = (int)HttpStatusCode.InternalServerError;
                _logger.LogError(exception, "An unhandled system exception occurred.");
                responseModel = new { error = "An unexpected error occurred. Please try again later." };
                break;
        }

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(responseModel, JsonOptions));
    }
}
