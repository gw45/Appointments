using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication7.Data;
using WebApplication7.DTOs;
using WebApplication7.Models;
using WebApplication7.Services;

namespace WebApplication7.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SystemAdmin")]
public class TenantController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly MasterDbContext _masterContext;
    private readonly ITenantDbContextFactory _tenantDbFactory;

    public TenantController(
        ITenantService tenantService,
        MasterDbContext masterContext,
        ITenantDbContextFactory tenantDbFactory)
    {
        _tenantService = tenantService;
        _masterContext = masterContext;
        _tenantDbFactory = tenantDbFactory;
    }

    [HttpPost]
    public async Task<ActionResult<CreateTenantResponse>> CreateTenant([FromBody] CreateTenantRequest request)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.TenantName))
        {
            return BadRequest(new { message = "Tenant name is required" });
        }

        // Check if tenant already exists
        var existingTenant = await _masterContext.Tenants
            .FirstOrDefaultAsync(t => t.Name == request.TenantName);

        if (existingTenant != null)
        {
            return Conflict(new { message = "Tenant with this name already exists" });
        }

        // Create tenant and database
        var tenant = await _tenantService.CreateTenantAsync(request.TenantName);

        // Create tenant admin user in the tenant database
        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenant.Id);

        var adminRole = await tenantContext.Roles
            .FirstOrDefaultAsync(r => r.Name == RoleNames.TenantAdmin);

        if (adminRole == null)
        {
            return StatusCode(500, new { message = "Failed to create tenant roles" });
        }

        var adminUser = new User
        {
            Email = request.AdminEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.AdminPassword),
            FirstName = request.AdminFirstName,
            LastName = request.AdminLastName,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            TenantId = tenant.Id
        };

        tenantContext.Users.Add(adminUser);
        await tenantContext.SaveChangesAsync();

        var userRole = new UserRole
        {
            UserId = adminUser.Id,
            RoleId = adminRole.Id,
            TenantId = tenant.Id
        };

        tenantContext.UserRoles.Add(userRole);
        await tenantContext.SaveChangesAsync();

        return Ok(new CreateTenantResponse
        {
            TenantId = tenant.Id,
            TenantName = tenant.Name,
            Message = "Tenant created successfully with admin user"
        });
    }

    [HttpGet]
    public async Task<ActionResult<List<Tenant>>> GetAllTenants()
    {
        var tenants = await _tenantService.GetAllTenantsAsync();
        return Ok(tenants);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Tenant>> GetTenant(int id)
    {
        var tenant = await _tenantService.GetTenantByIdAsync(id);
        if (tenant == null)
        {
            return NotFound(new { message = "Tenant not found" });
        }

        return Ok(tenant);
    }
}
