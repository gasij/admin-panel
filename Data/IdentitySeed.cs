using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace ktadmi.Data;

public static class IdentitySeed
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var hostEnvironment = services.GetRequiredService<IHostEnvironment>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeed));

        foreach (var roleName in new[] { AdminRole, UserRole })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole(roleName));
        }

        var adminEmail = configuration["AdminSeed:Email"] ?? "admin@local.test";
        var adminPassword = configuration["AdminSeed:Password"] ?? "Admin123!";
        var resetPasswordOnStartup = configuration.GetValue("AdminSeed:ResetPasswordOnStartup", false)
            || (hostEnvironment.IsDevelopment()
                && configuration.GetValue("AdminSeed:ResetPasswordOnStartupInDevelopment", true));

        ApplicationUser? adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AdminRole);
                logger.LogInformation("Создан администратор {Email}.", adminEmail);
            }
            else
                logger.LogError("Не удалось создать администратора: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        if (!await userManager.IsInRoleAsync(adminUser, AdminRole))
            await userManager.AddToRoleAsync(adminUser, AdminRole);

        if (resetPasswordOnStartup && hostEnvironment.IsDevelopment())
        {
            await userManager.SetLockoutEndDateAsync(adminUser, null);
            await userManager.ResetAccessFailedCountAsync(adminUser);

            var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
            var resetResult = await userManager.ResetPasswordAsync(adminUser, token, adminPassword);
            if (!resetResult.Succeeded)
            {
                await userManager.RemovePasswordAsync(adminUser);
                var addPwd = await userManager.AddPasswordAsync(adminUser, adminPassword);
                if (!addPwd.Succeeded)
                    logger.LogError("Сброс пароля админа не удался: {Errors}",
                        string.Join("; ", addPwd.Errors.Select(e => e.Description)));
                else
                    logger.LogWarning("Пароль админа задан через AddPassword (ResetPassword не сработал).");
            }
            else
                logger.LogInformation("Пароль администратора {Email} обновлён из конфигурации (Development).", adminEmail);
        }
    }
}
