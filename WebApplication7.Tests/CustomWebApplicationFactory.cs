using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebApplication7.Data;

namespace WebApplication7.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private static readonly object _lock = new object();
    private static int _instanceCounter = 0;
    private readonly string _testDatabaseName;

    public CustomWebApplicationFactory()
    {
        lock (_lock)
        {
            _instanceCounter++;
            _testDatabaseName = $"test_master_{_instanceCounter}_{Guid.NewGuid():N}.db";
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registrations
            var masterDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<MasterDbContext>));

            if (masterDescriptor != null)
            {
                services.Remove(masterDescriptor);
            }

            // Add unique database for this test instance
            services.AddDbContext<MasterDbContext>(options =>
            {
                options.UseSqlite($"Data Source={_testDatabaseName}");
            });

            // Build the service provider and create the database
            var sp = services.BuildServiceProvider();

            using var scope = sp.CreateScope();
            var scopedServices = scope.ServiceProvider;
            var masterDb = scopedServices.GetRequiredService<MasterDbContext>();

            masterDb.Database.EnsureDeleted();
            masterDb.Database.EnsureCreated();

            // Seed System Admin for testing
            SeedSystemAdmin(masterDb);
        });
    }

    private void SeedSystemAdmin(MasterDbContext context)
    {
        var systemAdminRole = context.Roles.FirstOrDefault(r => r.Name == "SystemAdmin");
        if (systemAdminRole == null)
        {
            return;
        }

        var adminUser = new Models.User
        {
            Email = "systemadmin@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            FirstName = "System",
            LastName = "Admin",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            TenantId = null
        };

        context.Users.Add(adminUser);
        context.SaveChanges();

        var userRole = new Models.UserRole
        {
            UserId = adminUser.Id,
            RoleId = systemAdminRole.Id,
            TenantId = null
        };

        context.UserRoles.Add(userRole);
        context.SaveChanges();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        // Clean up test master database
        try
        {
            if (File.Exists(_testDatabaseName))
            {
                File.Delete(_testDatabaseName);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }

        // Clean up tenant databases
        try
        {
            var databasesPath = Path.Combine(Directory.GetCurrentDirectory(), "Databases");
            if (Directory.Exists(databasesPath))
            {
                var files = Directory.GetFiles(databasesPath, "*.db");
                foreach (var file in files)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // Ignore individual file deletion errors
                    }
                }
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }
}
