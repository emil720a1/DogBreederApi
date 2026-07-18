using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using FluentAssertions;
using DogBreederApi.Infrastructure.Services;
using DogBreederApi.Middlewares;

namespace DogBreederApi.Tests;

public class BreederIdentificationMiddlewareTests
{
    private readonly CurrentBreederContext _breederContext;
    private readonly BreederIdentificationMiddleware _middleware;
    private bool _nextWasCalled;

    public BreederIdentificationMiddlewareTests()
    {
        _breederContext = new CurrentBreederContext();
        _nextWasCalled = false;
        _middleware = new BreederIdentificationMiddleware(_ =>
        {
            _nextWasCalled = true;
            return Task.CompletedTask;
        });
    }

    private DefaultHttpContext CreateHttpContext(string path, string? breederIdHeader = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        // Register CurrentBreederContext in the request's service provider
        var services = new ServiceCollection();
        services.AddScoped(_ => _breederContext);
        context.RequestServices = services.BuildServiceProvider();

        if (breederIdHeader is not null)
        {
            context.Request.Headers["X-Breeder-Id"] = breederIdHeader;
        }

        return context;
    }

    [Fact]
    public async Task InvokeAsync_NonApiRoute_ShouldPassThroughWithoutValidation()
    {
        // Arrange — no header, but path is /swagger
        var context = CreateHttpContext("/swagger/index.html");

        // Act
        await _middleware.InvokeAsync(context);

        // Assert
        _nextWasCalled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_ApiRouteWithoutHeader_ShouldReturn401()
    {
        // Arrange
        var context = CreateHttpContext("/api/litters");

        // Act
        await _middleware.InvokeAsync(context);

        // Assert
        _nextWasCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_ApiRouteWithInvalidGuid_ShouldReturn401()
    {
        // Arrange
        var context = CreateHttpContext("/api/litters", "not-a-guid");

        // Act
        await _middleware.InvokeAsync(context);

        // Assert
        _nextWasCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_ApiRouteWithValidGuid_ShouldSetBreederContextAndCallNext()
    {
        // Arrange
        var breederId = Guid.NewGuid();
        var context = CreateHttpContext("/api/litters", breederId.ToString());

        // Act
        await _middleware.InvokeAsync(context);

        // Assert
        _nextWasCalled.Should().BeTrue();
        _breederContext.BreederId.Should().Be(breederId);
    }
}
