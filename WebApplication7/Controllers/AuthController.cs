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
public class AuthController : ControllerBase
{
    private readonly MasterDbContext _masterContext;
    private readonly ITenantDbContextFactory _tenantDbFactory;
    private readonly IJwtService _jwtService;

    public AuthController(
        MasterDbContext masterContext,
        ITenantDbContextFactory tenantDbFactory,
        IJwtService jwtService)
    {
        _masterContext = masterContext;
        _tenantDbFactory = tenantDbFactory;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        User? user = null;
        List<string> roles = new();

        // System Admin login (no tenant context)
        if (!request.TenantId.HasValue)
        {
            user = await _masterContext.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Email == request.Email && u.TenantId == null);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }

            roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        }
        else
        {
            // Tenant user login
            await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(request.TenantId.Value);

            user = await tenantContext.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }

            roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        }

        if (!user.IsActive)
        {
            return Unauthorized(new { message = "User account is inactive" });
        }

        var token = _jwtService.GenerateToken(user.Id, user.Email, request.TenantId, roles);

        return Ok(new LoginResponse
        {
            Token = token,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            TenantId = request.TenantId,
            Roles = roles
        });
    }
}
