using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HikeConnect.Infrastructure.Contexts;

/// <summary>
/// Фабрика для design-time команд EF (<c>dotnet ef migrations add</c>, <c>database update</c>).
/// Строку подключения можно переопределить переменной окружения <c>ConnectionStrings__DefaultConnection</c>.
/// </summary>
public class HikeConnectContextFactory : IDesignTimeDbContextFactory<HikeConnectContext>
{
    public HikeConnectContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=hikeconnect;Username=ulquaza;Password=blondesarethebest";

        var optionsBuilder = new DbContextOptionsBuilder<HikeConnectContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new HikeConnectContext(optionsBuilder.Options);
    }
}
