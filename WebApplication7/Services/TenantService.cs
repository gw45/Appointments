using Microsoft.EntityFrameworkCore;
using WebApplication7.Data;
using WebApplication7.Models;

namespace WebApplication7.Services;

public interface ITenantService
{
    Task<Tenant?> GetTenantByIdAsync(int tenantId);
    Task<Tenant> CreateTenantAsync(string tenantName);
    Task<List<Tenant>> GetAllTenantsAsync();
}

public class TenantService : ITenantService
{
    private readonly MasterDbContext _masterContext;
    private readonly IConfiguration _configuration;

    public TenantService(MasterDbContext masterContext, IConfiguration configuration)
    {
        _masterContext = masterContext;
        _configuration = configuration;
    }

    public async Task<Tenant?> GetTenantByIdAsync(int tenantId)
    {
        return await _masterContext.Tenants.FindAsync(tenantId);
    }

    public async Task<List<Tenant>> GetAllTenantsAsync()
    {
        return await _masterContext.Tenants.Where(t => t.IsActive).ToListAsync();
    }

    public async Task<Tenant> CreateTenantAsync(string tenantName)
    {
        // Create tenant database path
        var databasesPath = Path.Combine(Directory.GetCurrentDirectory(), "Databases");
        if (!Directory.Exists(databasesPath))
        {
            Directory.CreateDirectory(databasesPath);
        }

        var sanitizedName = string.Join("_", tenantName.Split(Path.GetInvalidFileNameChars()));
        var dbFileName = $"tenant_{sanitizedName}_{Guid.NewGuid():N}.db";
        var dbPath = Path.Combine(databasesPath, dbFileName);
        var connectionString = $"Data Source={dbPath}";

        // Create tenant record
        var tenant = new Tenant
        {
            Name = tenantName,
            ConnectionString = connectionString,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _masterContext.Tenants.Add(tenant);
        await _masterContext.SaveChangesAsync();

        // Create and initialize tenant database
        var optionsBuilder = new DbContextOptionsBuilder<TenantDbContext>();
        optionsBuilder.UseSqlite(connectionString);

        using var tenantContext = new TenantDbContext(optionsBuilder.Options);
        await tenantContext.Database.EnsureCreatedAsync();

        return tenant;
    }
}
