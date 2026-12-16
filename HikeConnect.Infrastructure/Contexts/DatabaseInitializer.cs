using HikeConnect.Core.Entities;
using HikeConnect.Core.Security;
using HikeConnect.Core.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HikeConnect.Infrastructure.Contexts
{
    /// <summary>
    /// Подготовка базы при старте приложения: применение миграций, базовые роли и bootstrap-администратор.
    /// Роль по умолчанию нужна регистрации — AuthService добавляет её новому пользователю,
    /// поэтому на пустой базе без ролей регистрация завершается ошибкой.
    /// </summary>
    public static class DatabaseInitializer
    {
        public const string DefaultRole = RoleNames.Hiker;

        public static readonly IReadOnlyList<string> DefaultRoles = [RoleNames.Hiker, RoleNames.Admin];

        public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(services);

            var context = services.GetRequiredService<HikeConnectContext>();
            await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            foreach (var roleName in DefaultRoles)
            {
                if (await roleManager.RoleExistsAsync(roleName).ConfigureAwait(false))
                    continue;

                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName)).ConfigureAwait(false);
            }

            await EnsureBootstrapAdminAsync(services, cancellationToken).ConfigureAwait(false);
        }

        private static async Task EnsureBootstrapAdminAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            var configuration = services.GetService<IConfiguration>();
            var settings = configuration?.GetSection(AdminBootstrapSettings.SectionName).Get<AdminBootstrapSettings>();
            if (settings is not { IsConfigured: true })
                return;

            var logger = services.GetService<ILoggerFactory>()?.CreateLogger("DatabaseInitializer");
            var userManager = services.GetRequiredService<UserManager<User>>();

            var email = settings.Email!.Trim();
            var userName = settings.UserName!.Trim();

            var admin = await userManager.FindByEmailAsync(email).ConfigureAwait(false)
                        ?? await userManager.FindByNameAsync(userName).ConfigureAwait(false);

            if (admin is null)
            {
                admin = new User
                {
                    UserName = userName,
                    Email = email,
                    FullName = userName,
                    RegisteredAt = DateTime.UtcNow,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(admin, settings.Password!).ConfigureAwait(false);
                if (!createResult.Succeeded)
                {
                    logger?.LogError(
                        "Bootstrap admin was not created: {Errors}",
                        string.Join("; ", createResult.Errors.Select(error => error.Description)));
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin).ConfigureAwait(false))
                await userManager.AddToRoleAsync(admin, RoleNames.Admin).ConfigureAwait(false);
        }
    }
}
