using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HikeConnect.Infrastructure.Contexts
{
    /// <summary>
    /// Подготовка базы при старте приложения: применение миграций и базовые роли.
    /// Роль по умолчанию нужна регистрации — AuthService добавляет её новому пользователю,
    /// поэтому на пустой базе без ролей регистрация завершается ошибкой.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static readonly IReadOnlyList<string> DefaultRoles = ["Пользователь", "Admin"];

        public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(services);

            var context = services.GetRequiredService<HikeConnectContext>();
            await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            foreach (var roleName in DefaultRoles)
            {
                if (await roleManager.RoleExistsAsync(roleName).ConfigureAwait(false))
                {
                    continue;
                }

                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName)).ConfigureAwait(false);
            }
        }
    }
}
