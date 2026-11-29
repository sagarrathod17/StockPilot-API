using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StockPilot.Domain.Entities.Identity;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Infrastructure.Persistence.Seeders;

public static class DbSeeder
{
    public static readonly string[] DefaultRoles =
    [
        "Super Admin",
        "Admin",
        "Warehouse Manager",
        "Employee",
        "Accountant"
    ];

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();

        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            await SeedRolesAsync(roleManager);
            await SeedAdminUserAsync(userManager);
            await SeedMasterDataAsync(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var roleName in DefaultRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName)
                {
                    Description = $"{roleName} role",
                    IsActive = true
                });
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager)
    {
        const string adminEmail = "admin@stockpilot.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FirstName = "Super",
                LastName = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, "Admin@12345");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Super Admin");
            }
        }
    }

    private static async Task SeedMasterDataAsync(ApplicationDbContext context)
    {
        if (!await context.UnitsOfMeasure.AnyAsync())
        {
            context.UnitsOfMeasure.AddRange(
                new UnitOfMeasure { Name = "Pieces", Abbreviation = "pcs", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Kilogram", Abbreviation = "kg", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Box", Abbreviation = "box", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Litre", Abbreviation = "ltr", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Countries.AnyAsync())
        {
            var india = new Country { Name = "India", Code = "IN", CreatedBy = "system" };
            var usa = new Country { Name = "United States", Code = "US", CreatedBy = "system" };
            context.Countries.AddRange(india, usa);
            await context.SaveChangesAsync();

            var mh = new State { Name = "Maharashtra", Code = "MH", CountryId = india.Id, CreatedBy = "system" };
            var gj = new State { Name = "Gujarat", Code = "GJ", CountryId = india.Id, CreatedBy = "system" };
            var ca = new State { Name = "California", Code = "CA", CountryId = usa.Id, CreatedBy = "system" };
            context.States.AddRange(mh, gj, ca);
            await context.SaveChangesAsync();

            context.Cities.AddRange(
                new City { Name = "Mumbai", StateId = mh.Id, CreatedBy = "system" },
                new City { Name = "Pune", StateId = mh.Id, CreatedBy = "system" },
                new City { Name = "Ahmedabad", StateId = gj.Id, CreatedBy = "system" },
                new City { Name = "San Francisco", StateId = ca.Id, CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { Name = "Electronics", Description = "Electronic devices and components", CreatedBy = "system" },
                new Category { Name = "Office Supplies", Description = "Stationery and office essentials", CreatedBy = "system" },
                new Category { Name = "Packaging", Description = "Boxes, tapes, and shipping materials", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Brands.AnyAsync())
        {
            context.Brands.AddRange(
                new Brand { Name = "Generic", Description = "Standard unbranded items", CreatedBy = "system" },
                new Brand { Name = "Logitech", Description = "Computer peripherals", CreatedBy = "system" },
                new Brand { Name = "Dell", Description = "Enterprise hardware", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }
    }
}
