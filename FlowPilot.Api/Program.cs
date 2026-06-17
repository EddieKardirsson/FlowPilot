using FlowPilot.Api.Services;
using FlowPilot.Infrastructure;
using FlowPilot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure (EF Core, repositories, HTTP-klienter, settings)
builder.Services.AddInfrastructure(builder.Configuration);

// Application services
builder.Services.AddScoped<IRecordingService, RecordingService>();
builder.Services.AddScoped<IDraftService, DraftService>();

// Controllers + OpenAPI – enums serialiseras som strings (t.ex. "PendingApproval" inte 0)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

// Global felhanterare – returnerar strukturerad JSON oavsett exceptiontyp
app.UseExceptionHandler(errApp => errApp.Run(async context =>
{
    var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, message) = ex switch
    {
        KeyNotFoundException => (StatusCodes.Status404NotFound, ex.Message),
        UnauthorizedAccessException => (StatusCodes.Status403Forbidden, ex.Message),
        InvalidOperationException => (StatusCodes.Status400BadRequest, ex.Message),
        _ => (StatusCodes.Status500InternalServerError, "Ett oväntat fel inträffade.")
    };

    context.Response.StatusCode = status;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsJsonAsync(new { error = message });
}));

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Demo/dev: skapa databasschemat automatiskt utan migration (fungerar med SQLite och Postgres)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db       = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var demoMode = app.Configuration.GetValue<bool>("DemoMode");
    var logger   = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    db.Database.EnsureCreated();

    if (demoMode)
        logger.LogWarning(
            "⚠  DEMO-LÄGE aktivt – DemoCrmClient används (ingen riktig Pipedrive-anslutning). " +
            "Seeda databasen via POST http://localhost:5000/api/demo/seed");
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();

// Gör Program tillgänglig för integrationstester
public partial class Program { }
