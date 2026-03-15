using Microsoft.EntityFrameworkCore;
using WebApplication7.Data;

namespace WebApplication7.Services;

public interface ITenantDbContextFactory
{
    Task<TenantDbContext> CreateDbContextAsync(int tenantId);
}

public class TenantDbContextFactory : ITenantDbContextFactory
{
    private readonly ITenantService _tenantService;

    public TenantDbContextFactory(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    public async Task<TenantDbContext> CreateDbContextAsync(int tenantId)
    {
        var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
        if (tenant == null)
        {
            throw new InvalidOperationException($"Tenant with ID {tenantId} not found");
        }

        var optionsBuilder = new DbContextOptionsBuilder<TenantDbContext>();
        optionsBuilder.UseSqlite(tenant.ConnectionString);

        return new TenantDbContext(optionsBuilder.Options);
    }
}
