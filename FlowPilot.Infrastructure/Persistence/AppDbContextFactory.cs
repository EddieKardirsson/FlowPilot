using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FlowPilot.Infrastructure.Persistence;

/// <summary>
/// Används enbart av EF Core-verktyget (dotnet ef migrations).
/// Anslutningssträngen här är bara för lokal utveckling/migration – aldrig produktionsdata.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=flowpilot;Username=flowpilot;Password=dev_password");
        return new AppDbContext(optionsBuilder.Options);
    }
}
