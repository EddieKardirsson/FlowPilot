using FlowPilot.Api.Services;
using FlowPilot.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure (EF Core, repositories, HTTP-klienter, settings)
builder.Services.AddInfrastructure(builder.Configuration);

// Application services
builder.Services.AddScoped<IRecordingService, RecordingService>();
builder.Services.AddScoped<IDraftService, DraftService>();

// Controllers + OpenAPI
builder.Services.AddControllers();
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

app.UseHttpsRedirection();
app.MapControllers();
app.Run();

// Gör Program tillgänglig för integrationstester
public partial class Program { }
