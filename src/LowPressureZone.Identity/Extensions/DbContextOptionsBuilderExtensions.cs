using LowPressureZone.Identity.Domain;
using LowPressureZone.Identity.Domain.AppRoleAggregate;
using LowPressureZone.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Identity.Extensions;

public static class DbContextExtensions
{
    public static void SeedAdminUser(this DbContext context)
    {
        var users = context.Set<AppUser>();
        var roles = context.Set<AppRole>();
        if (!users.Any())
        {
            var seedData = GetSeedData();
            if (seedData is null)
                return;
            var hasher = new PasswordHasher<AppUser>();
            var user = CreateAdminUser(seedData);
            var tempPassword = PasswordGenerator.Generate(16);
            var passwordHash = hasher.HashPassword(user, tempPassword);
            user.PasswordHash = passwordHash;
            users.Add(user);

            var adminRole = roles.First(r => r.Name == RoleNames.Admin);
            var userRoles = context.Set<IdentityUserRole<Guid>>();
            userRoles.Add(new IdentityUserRole<Guid>
            {
                UserId = user.Id,
                RoleId = adminRole.Id
            });
        }

        context.SaveChanges();
    }

    public static async Task SeedAdminUserAsync(this DbContext context, CancellationToken ct)
    {
        var users = context.Set<AppUser>();
        var roles = context.Set<AppRole>();
        if (!await users.AnyAsync(ct))
        {
            var seedData = GetSeedData();
            if (seedData is null)
                return;
            var hasher = new PasswordHasher<AppUser>();
            var user = CreateAdminUser(seedData);
            var tempPassword = PasswordGenerator.Generate(16);
            var passwordHash = hasher.HashPassword(user, tempPassword);
            user.PasswordHash = passwordHash;
            users.Add(user);

            var adminRole = await roles.FirstAsync(r => r.Name == RoleNames.Admin, ct);
            var userRoles = context.Set<IdentityUserRole<Guid>>();
            userRoles.Add(new IdentityUserRole<Guid>
            {
                UserId = user.Id,
                RoleId = adminRole.Id
            });
        }

        await context.SaveChangesAsync(ct);
    }

    public static void SeedRoles(this DbContext context)
    {
        var roles = context.Set<AppRole>();
        foreach (var roleName in RoleNames.DatabaseRoles)
        {
            if (roles.Any(r => r.Name == roleName)) continue;
            roles.Add(AppRole.Create(roleName));
        }

        context.SaveChanges();
    }

    public static async Task SeedRolesAsync(this DbContext context, CancellationToken ct)
    {
        var roles = context.Set<AppRole>();
        foreach (var roleName in RoleNames.DatabaseRoles)
        {
            if (await roles.AnyAsync(r => r.Name == roleName, ct)) continue;
            roles.Add(AppRole.Create(roleName));
        }

        await context.SaveChangesAsync(ct);
    }

    private static AppUser CreateAdminUser(IdentitySeedData seedData)
    {
        var user = AppUser.Create(Guid.NewGuid(), seedData.AdminUsername, seedData.AdminEmail,
                                  seedData.AdminDisplayName).Value;
        user.AccessFailedCount = 0;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        user.NormalizedEmail = seedData.AdminEmail.ToUpperInvariant().Normalize();
        user.EmailConfirmed = true;
        user.LockoutEnabled = false;
        user.LockoutEnd = null;
        user.PhoneNumber = null;
        user.PhoneNumberConfirmed = false;
        user.SecurityStamp = Guid.NewGuid().ToString();
        user.TwoFactorEnabled = true;
        user.NormalizedUserName = seedData.AdminUsername.ToUpperInvariant().Normalize();
        return user;
    }

    private static IdentitySeedData? GetSeedData()
    {
        var config = new ConfigurationBuilder().AddJsonFile("appsettings.json")
                                               .AddJsonFile("appsettings.Development.json", true)
                                               .AddJsonFile("appsettings.Production.json", true)
                                               .AddEnvironmentVariables()
                                               .Build();
        var section = config.GetSection("SeedData:Identity");
        return section.Get<IdentitySeedData>();
    }
}

public static class DbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder ConfigureIdentitySeeding(this DbContextOptionsBuilder optionsBuilder)
    {
        return optionsBuilder.UseSeeding((context, _) =>
        {
            context.SeedRoles();
            context.SeedAdminUser();
        }).UseAsyncSeeding(async (context, _, ct) =>
        {
            await context.SeedRolesAsync(ct);
            await context.SeedAdminUserAsync(ct);
        });
    }
}