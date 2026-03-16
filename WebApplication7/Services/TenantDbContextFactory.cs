using Microsoft.EntityFrameworkCore;
using Appointments.Data;

namespace Appointments.Services;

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
