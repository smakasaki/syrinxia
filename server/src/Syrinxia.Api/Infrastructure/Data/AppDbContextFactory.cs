using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Syrinxia.Api.Infrastructure.Data;

/// <summary>
/// Design-time factory used only by EF Core CLI tools (dotnet ef migrations add).
/// Set: ConnectionStrings__Default=Host=localhost;Database=syrinxia;Username=syrinxia;Password=syrinxia
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Database=syrinxia_design;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
