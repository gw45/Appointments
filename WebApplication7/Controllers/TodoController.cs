using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication7.DTOs;
using WebApplication7.Middleware;
using WebApplication7.Models;
using WebApplication7.Services;

namespace WebApplication7.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "TenantAdmin,TenantEditor,TenantViewer")]
public class TodoController : ControllerBase
{
    private readonly ITenantDbContextFactory _tenantDbFactory;

    public TodoController(ITenantDbContextFactory tenantDbFactory)
    {
        _tenantDbFactory = tenantDbFactory;
    }

    [HttpPost]
    [Authorize(Roles = "TenantAdmin,TenantEditor")]
    public async Task<ActionResult<TodoResponse>> CreateTodo([FromBody] CreateTodoRequest request)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        // Validate assigned users exist
        if (request.AssignedToUserIds.Any())
        {
            var userCount = await tenantContext.Users
                .CountAsync(u => request.AssignedToUserIds.Contains(u.Id));

            if (userCount != request.AssignedToUserIds.Count)
            {
                return BadRequest(new { message = "One or more assigned users not found" });
            }
        }

        var todo = new TodoItem
        {
            Title = request.Title,
            Description = request.Description,
            IsCompleted = false,
            CreatedAt = DateTime.UtcNow,
            DueDate = request.DueDate,
            CreatedByUserId = userId
        };

        tenantContext.TodoItems.Add(todo);
        await tenantContext.SaveChangesAsync();

        // Create assignments
        foreach (var assignedUserId in request.AssignedToUserIds)
        {
            var assignment = new TodoAssignment
            {
                TodoItemId = todo.Id,
                AssignedToUserId = assignedUserId,
                AssignedAt = DateTime.UtcNow
            };

            tenantContext.TodoAssignments.Add(assignment);
        }

        await tenantContext.SaveChangesAsync();

        return Ok(new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            DueDate = todo.DueDate,
            CreatedByUserId = todo.CreatedByUserId,
            AssignedToUserIds = request.AssignedToUserIds
        });
    }

    [HttpGet]
    public async Task<ActionResult<List<TodoResponse>>> GetTodos()
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var todos = await tenantContext.TodoItems
            .Include(t => t.Assignments)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var response = todos.Select(t => new TodoResponse
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            IsCompleted = t.IsCompleted,
            CreatedAt = t.CreatedAt,
            DueDate = t.DueDate,
            CreatedByUserId = t.CreatedByUserId,
            AssignedToUserIds = t.Assignments.Select(a => a.AssignedToUserId).ToList()
        }).ToList();

        return Ok(response);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TodoResponse>> GetTodo(int id)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var todo = await tenantContext.TodoItems
            .Include(t => t.Assignments)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (todo == null)
        {
            return NotFound(new { message = "Todo not found" });
        }

        return Ok(new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            DueDate = todo.DueDate,
            CreatedByUserId = todo.CreatedByUserId,
            AssignedToUserIds = todo.Assignments.Select(a => a.AssignedToUserId).ToList()
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "TenantAdmin,TenantEditor")]
    public async Task<ActionResult<TodoResponse>> UpdateTodo(int id, [FromBody] UpdateTodoRequest request)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var todo = await tenantContext.TodoItems
            .Include(t => t.Assignments)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (todo == null)
        {
            return NotFound(new { message = "Todo not found" });
        }

        // Update fields
        if (request.Title != null)
            todo.Title = request.Title;

        if (request.Description != null)
            todo.Description = request.Description;

        if (request.IsCompleted.HasValue)
            todo.IsCompleted = request.IsCompleted.Value;

        if (request.DueDate.HasValue)
            todo.DueDate = request.DueDate;

        // Update assignments if provided
        if (request.AssignedToUserIds != null)
        {
            // Validate users exist
            var userCount = await tenantContext.Users
                .CountAsync(u => request.AssignedToUserIds.Contains(u.Id));

            if (userCount != request.AssignedToUserIds.Count)
            {
                return BadRequest(new { message = "One or more assigned users not found" });
            }

            // Remove old assignments
            tenantContext.TodoAssignments.RemoveRange(todo.Assignments);

            // Add new assignments
            foreach (var assignedUserId in request.AssignedToUserIds)
            {
                var assignment = new TodoAssignment
                {
                    TodoItemId = todo.Id,
                    AssignedToUserId = assignedUserId,
                    AssignedAt = DateTime.UtcNow
                };

                tenantContext.TodoAssignments.Add(assignment);
            }
        }

        await tenantContext.SaveChangesAsync();

        // Reload to get updated assignments
        await tenantContext.Entry(todo).Collection(t => t.Assignments).LoadAsync();

        return Ok(new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            DueDate = todo.DueDate,
            CreatedByUserId = todo.CreatedByUserId,
            AssignedToUserIds = todo.Assignments.Select(a => a.AssignedToUserId).ToList()
        });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "TenantAdmin,TenantEditor")]
    public async Task<ActionResult> DeleteTodo(int id)
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var todo = await tenantContext.TodoItems.FindAsync(id);

        if (todo == null)
        {
            return NotFound(new { message = "Todo not found" });
        }

        tenantContext.TodoItems.Remove(todo);
        await tenantContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("my-todos")]
    public async Task<ActionResult<List<TodoResponse>>> GetMyTodos()
    {
        var tenantId = HttpContext.GetTenantId();
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "Tenant context is required" });
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await using var tenantContext = await _tenantDbFactory.CreateDbContextAsync(tenantId.Value);

        var todos = await tenantContext.TodoItems
            .Include(t => t.Assignments)
            .Where(t => t.Assignments.Any(a => a.AssignedToUserId == userId))
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var response = todos.Select(t => new TodoResponse
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            IsCompleted = t.IsCompleted,
            CreatedAt = t.CreatedAt,
            DueDate = t.DueDate,
            CreatedByUserId = t.CreatedByUserId,
            AssignedToUserIds = t.Assignments.Select(a => a.AssignedToUserId).ToList()
        }).ToList();

        return Ok(response);
    }
}
