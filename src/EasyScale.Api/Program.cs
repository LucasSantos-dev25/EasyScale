using System.Text.Json;
using System.Text.Json.Serialization;
using EasyScale.Api.Data;
using EasyScale.Api.Extensions;
using EasyScale.Api.HealthChecks;
using EasyScale.Api.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    });

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgresql", tags: ["ready"]);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "EasyScale API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Project and task management API designed for large data volumes and stable cursor-based pagination.";
        return Task.CompletedTask;
    });
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMigrationsAsync();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapGet("/", (IWebHostEnvironment environment) => Results.Ok(new
{
    name = "EasyScale API",
    version = "v1",
    documentation = environment.IsDevelopment() ? "/scalar/v1" : null,
    health = new
    {
        live = "/health/live",
        ready = "/health/ready",
    },
})).ExcludeFromDescription();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
});

app.MapControllers();

app.Run();

public partial class Program
{
}
