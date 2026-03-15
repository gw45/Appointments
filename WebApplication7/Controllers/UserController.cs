using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication7.DTOs;
using WebApplication7.Middleware;
using WebApplication7.Models;
using WebApplication7.Services;

namespace WebApplication7.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly ITenantDbContextFactory _tenantDbFactory;

    public UserController(ITenantDbContextFactory tenantDbFactory)
    {
        _tenantDbFactory = tenantDbFactory;
    }

    [HttpPost]
    [Authorize(Roles = "TenantAdmin")]
    public async Task<ActionResult<UserResponse>> CreateUser([FromBody] CreateUserRequest request)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        // Check if user already exists
        var existingUser = await tenantContext.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (existingUser != null)
        {
            return Conflict(new { message = "User with this email already exists" });
        }

        // Create user
        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            TenantId = tenantId.Value
        };

        tenantContext.Users.Add(user);
        await tenantContext.SaveChangesAsync();

        // Assign roles
        foreach (var roleName in request.Roles)
        {
            var role = await tenantContext.Roles
                .FirstOrDefaultAsync(r => r.Name == roleName);

            if (role != null)
            {
                var userRole = new UserRole
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    TenantId = tenantId.Value
                };

                tenantContext.UserRoles.Add(userRole);
            }
        }

        await tenantContext.SaveChangesAsync();

        return Ok(new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = request.Roles,
            IsActive = user.IsActive
        });
    }

    [HttpGet]
    [Authorize(Roles = "TenantAdmin,TenantEditor,TenantViewer")]
    public async Task<ActionResult<List<UserResponse>>> GetUsers()
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var users = await tenantContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Where(u => u.IsActive)
            .ToListAsync();

        var response = users.Select(u => new UserResponse
        {
            Id = u.Id,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList(),
            IsActive = u.IsActive
        }).ToList();

        return Ok(response);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "TenantAdmin,TenantEditor,TenantViewer")]
    public async Task<ActionResult<UserResponse>> GetUser(int id)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var user = await tenantContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        return Ok(new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList(),
            IsActive = user.IsActive
        });
    }
}
