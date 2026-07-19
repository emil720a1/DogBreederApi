using DogBreederApi.Application.Interfaces;
using DogBreederApi.Application.Services;
using DogBreederApi.Domain.Interfaces;
using DogBreederApi.Infrastructure.Persistence;
using DogBreederApi.Infrastructure.Persistence.Repositories;
using DogBreederApi.Infrastructure.Services;
using DogBreederApi.Middlewares;
using DogBreederApi.Filters;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=dogbreeder.db"));

builder.Services.AddSingleton(TimeProvider.System);

// Domain / Infrastructure
builder.Services.AddScoped<ILitterRepository, LitterRepository>();
builder.Services.AddScoped<IBreederBenefitRepository, BreederBenefitRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<INotificationService, MockNotificationService>();

// Current breeder context (forwarding registration — same instance per request)
builder.Services.AddScoped<CurrentBreederContext>();
builder.Services.AddScoped<ICurrentBreederContext>(sp => sp.GetRequiredService<CurrentBreederContext>());

// Application
builder.Services.AddScoped<ILitterAppService, LitterAppService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowViteFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.OperationFilter<SwaggerHeaderFilter>();
});

var app = builder.Build();

app.UseCors("AllowViteFrontend");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<BreederIdentificationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
