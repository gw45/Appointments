using Microsoft.AspNetCore.Authorization;

namespace WebApplication7.Authorization;

public class TenantAuthorizationRequirement : IAuthorizationRequirement
{
    public string[] AllowedRoles { get; }

    public TenantAuthorizationRequirement(params string[] allowedRoles)
    {
        AllowedRoles = allowedRoles;
    }
}

public class TenantAuthorizationHandler : AuthorizationHandler<TenantAuthorizationRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TenantAuthorizationRequirement requirement)
    {
        // Verify user is authenticated
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        // Verify user has tenant context (except for SystemAdmin)
        var isSystemAdmin = context.User.IsInRole("SystemAdmin");
        var hasTenantId = context.User.FindFirst("tenantId") != null;

        if (!isSystemAdmin && !hasTenantId)
        {
            return Task.CompletedTask;
        }

        // Verify user has one of the allowed roles
        foreach (var role in requirement.AllowedRoles)
        {
            if (context.User.IsInRole(role))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }
        }

        return Task.CompletedTask;
    }
}
