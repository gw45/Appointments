using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WebApplication7.DTOs;
using Xunit;

namespace WebApplication7.Tests;

[Collection("Sequential")]
public class TodoManagementTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private string? _tenantAdminToken;
    private string? _editorToken;
    private string? _viewerToken;
    private int _tenantId;
    private int _editor1UserId;
    private int _editor2UserId;

    public TodoManagementTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        // Give the database a moment to initialize
        await Task.Delay(100);

        // Login as System Admin
        var systemLoginRequest = new LoginRequest
        {
            Email = "systemadmin@test.com",
            Password = "Admin@123",
            TenantId = null
        };

        var systemLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", systemLoginRequest);
        if (!systemLoginResponse.IsSuccessStatusCode)
        {
            var error = await systemLoginResponse.Content.ReadAsStringAsync();
            throw new Exception($"System login failed: {error}");
        }

        var systemLoginResult = await systemLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        var systemAdminToken = systemLoginResult!.Token;

        // Create a tenant
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", systemAdminToken);

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Project Management Co {Guid.NewGuid():N}",
            AdminEmail = $"admin{Guid.NewGuid():N}@projectmgmt.com",
            AdminPassword = "Admin@123",
            AdminFirstName = "Project",
            AdminLastName = "Admin"
        };

        var tenantResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        if (!tenantResponse.IsSuccessStatusCode)
        {
            var error = await tenantResponse.Content.ReadAsStringAsync();
            throw new Exception($"Tenant creation failed: {error}");
        }

        var tenantResult = await tenantResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        _tenantId = tenantResult!.TenantId;

        // Wait for tenant database initialization
        await Task.Delay(200);

        // Login as Tenant Admin
        var tenantLoginRequest = new LoginRequest
        {
            Email = createTenantRequest.AdminEmail,
            Password = "Admin@123",
            TenantId = _tenantId
        };

        var tenantLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", tenantLoginRequest);
        if (!tenantLoginResponse.IsSuccessStatusCode)
        {
            var error = await tenantLoginResponse.Content.ReadAsStringAsync();
            throw new Exception($"Tenant admin login failed: {error}");
        }

        var tenantLoginResult = await tenantLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        _tenantAdminToken = tenantLoginResult!.Token;

        // Create test users
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var editor1 = new CreateUserRequest
        {
            Email = "editor1@projectmgmt.com",
            Password = "Editor@123",
            FirstName = "Editor",
            LastName = "One",
            Roles = new List<string> { "TenantEditor" }
        };

        var editor1Response = await _client.PostAsJsonAsync("/api/user", editor1);
        if (!editor1Response.IsSuccessStatusCode)
        {
            var error = await editor1Response.Content.ReadAsStringAsync();
            throw new Exception($"Editor1 creation failed: {error}");
        }

        var editor1Result = await editor1Response.Content.ReadFromJsonAsync<UserResponse>();
        _editor1UserId = editor1Result!.Id;

        var editor2 = new CreateUserRequest
        {
            Email = "editor2@projectmgmt.com",
            Password = "Editor@123",
            FirstName = "Editor",
            LastName = "Two",
            Roles = new List<string> { "TenantEditor" }
        };

        var editor2Response = await _client.PostAsJsonAsync("/api/user", editor2);
        if (!editor2Response.IsSuccessStatusCode)
        {
            var error = await editor2Response.Content.ReadAsStringAsync();
            throw new Exception($"Editor2 creation failed: {error}");
        }

        var editor2Result = await editor2Response.Content.ReadFromJsonAsync<UserResponse>();
        _editor2UserId = editor2Result!.Id;

        var viewer = new CreateUserRequest
        {
            Email = "viewer@projectmgmt.com",
            Password = "Viewer@123",
            FirstName = "View",
            LastName = "Only",
            Roles = new List<string> { "TenantViewer" }
        };

        var viewerResponse = await _client.PostAsJsonAsync("/api/user", viewer);
        if (!viewerResponse.IsSuccessStatusCode)
        {
            var error = await viewerResponse.Content.ReadAsStringAsync();
            throw new Exception($"Viewer creation failed: {error}");
        }

        // Get editor token
        _client.DefaultRequestHeaders.Authorization = null;
        var editorLoginRequest = new LoginRequest
        {
            Email = "editor1@projectmgmt.com",
            Password = "Editor@123",
            TenantId = _tenantId
        };

        var editorLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", editorLoginRequest);
        if (!editorLoginResponse.IsSuccessStatusCode)
        {
            var error = await editorLoginResponse.Content.ReadAsStringAsync();
            throw new Exception($"Editor login failed: {error}");
        }

        var editorLoginResult = await editorLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        _editorToken = editorLoginResult!.Token;

        // Get viewer token
        var viewerLoginRequest = new LoginRequest
        {
            Email = "viewer@projectmgmt.com",
            Password = "Viewer@123",
            TenantId = _tenantId
        };

        var viewerLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", viewerLoginRequest);
        if (!viewerLoginResponse.IsSuccessStatusCode)
        {
            var error = await viewerLoginResponse.Content.ReadAsStringAsync();
            throw new Exception($"Viewer login failed: {error}");
        }

        var viewerLoginResult = await viewerLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        _viewerToken = viewerLoginResult!.Token;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Create")]
    public async Task Test01_CreateTodo_AsAdmin_Success()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Complete project documentation",
            Description = "Write comprehensive documentation for the project",
            DueDate = DateTime.UtcNow.AddDays(7),
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.Equal("Complete project documentation", result.Title);
        Assert.False(result.IsCompleted);
        Assert.Contains(_editor1UserId, result.AssignedToUserIds);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Create")]
    public async Task Test02_CreateTodo_WithMultipleAssignees_Success()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _editorToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Team meeting preparation",
            Description = "Prepare agenda and materials for team meeting",
            DueDate = DateTime.UtcNow.AddDays(2),
            AssignedToUserIds = new List<int> { _editor1UserId, _editor2UserId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(result);
        Assert.Equal(2, result.AssignedToUserIds.Count);
        Assert.Contains(_editor1UserId, result.AssignedToUserIds);
        Assert.Contains(_editor2UserId, result.AssignedToUserIds);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Create")]
    public async Task Test03_CreateTodo_AsViewer_ShouldFail()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _viewerToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Should not be created",
            Description = "This should fail",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Read")]
    public async Task Test04_GetAllTodos_Success()
    {
        // Arrange - Create some todos first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var todo1 = new CreateTodoRequest
        {
            Title = "Todo 1",
            Description = "First todo item",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var todo2 = new CreateTodoRequest
        {
            Title = "Todo 2",
            Description = "Second todo item",
            AssignedToUserIds = new List<int> { _editor2UserId }
        };

        await _client.PostAsJsonAsync("/api/todo", todo1);
        await _client.PostAsJsonAsync("/api/todo", todo2);

        // Act
        var response = await _client.GetAsync("/api/todo");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var todos = await response.Content.ReadFromJsonAsync<List<TodoResponse>>();
        Assert.NotNull(todos);
        Assert.True(todos.Count >= 2);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Read")]
    public async Task Test05_GetTodoById_Success()
    {
        // Arrange - Create a todo first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _editorToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Specific todo",
            Description = "This is a specific todo",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        // Act
        var response = await _client.GetAsync($"/api/todo/{createdTodo!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(todo);
        Assert.Equal(createdTodo.Id, todo.Id);
        Assert.Equal("Specific todo", todo.Title);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Update")]
    public async Task Test06_UpdateTodo_AsEditor_Success()
    {
        // Arrange - Create a todo first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _editorToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Original title",
            Description = "Original description",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        var updateRequest = new UpdateTodoRequest
        {
            Title = "Updated title",
            Description = "Updated description",
            IsCompleted = true
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/todo/{createdTodo!.Id}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedTodo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(updatedTodo);
        Assert.Equal("Updated title", updatedTodo.Title);
        Assert.Equal("Updated description", updatedTodo.Description);
        Assert.True(updatedTodo.IsCompleted);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Update")]
    public async Task Test07_UpdateTodoAssignments_Success()
    {
        // Arrange - Create a todo first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Task with reassignment",
            Description = "This task will be reassigned",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        var updateRequest = new UpdateTodoRequest
        {
            AssignedToUserIds = new List<int> { _editor2UserId }
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/todo/{createdTodo!.Id}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedTodo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(updatedTodo);
        Assert.Single(updatedTodo.AssignedToUserIds);
        Assert.Contains(_editor2UserId, updatedTodo.AssignedToUserIds);
        Assert.DoesNotContain(_editor1UserId, updatedTodo.AssignedToUserIds);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Update")]
    public async Task Test08_UpdateTodo_AsViewer_ShouldFail()
    {
        // Arrange - Create a todo as admin
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Protected todo",
            Description = "Viewer should not edit this",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        // Try to update as viewer
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _viewerToken);

        var updateRequest = new UpdateTodoRequest
        {
            Title = "Should not update"
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/todo/{createdTodo!.Id}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Delete")]
    public async Task Test09_DeleteTodo_AsAdmin_Success()
    {
        // Arrange - Create a todo first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Todo to delete",
            Description = "This will be deleted",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        // Act
        var response = await _client.DeleteAsync($"/api/todo/{createdTodo!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Verify it's actually deleted
        var getResponse = await _client.GetAsync($"/api/todo/{createdTodo.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Delete")]
    public async Task Test10_DeleteTodo_AsViewer_ShouldFail()
    {
        // Arrange - Create a todo as admin
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Protected from deletion",
            Description = "Viewer should not delete this",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);
        var createdTodo = await createResponse.Content.ReadFromJsonAsync<TodoResponse>();

        // Try to delete as viewer
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _viewerToken);

        // Act
        var response = await _client.DeleteAsync($"/api/todo/{createdTodo!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Read")]
    public async Task Test11_GetMyTodos_OnlyShowsAssignedTodos()
    {
        // Arrange - Create todos assigned to different users
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var todo1 = new CreateTodoRequest
        {
            Title = "Editor1's todo",
            Description = "Assigned to editor 1",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        var todo2 = new CreateTodoRequest
        {
            Title = "Editor2's todo",
            Description = "Assigned to editor 2",
            AssignedToUserIds = new List<int> { _editor2UserId }
        };

        var todo3 = new CreateTodoRequest
        {
            Title = "Both editors' todo",
            Description = "Assigned to both",
            AssignedToUserIds = new List<int> { _editor1UserId, _editor2UserId }
        };

        await _client.PostAsJsonAsync("/api/todo", todo1);
        await _client.PostAsJsonAsync("/api/todo", todo2);
        await _client.PostAsJsonAsync("/api/todo", todo3);

        // Act - Get todos for editor1
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _editorToken);
        var response = await _client.GetAsync("/api/todo/my-todos");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var myTodos = await response.Content.ReadFromJsonAsync<List<TodoResponse>>();
        Assert.NotNull(myTodos);
        Assert.True(myTodos.Count >= 2); // Editor1's todo and shared todo
        Assert.All(myTodos, todo => Assert.Contains(_editor1UserId, todo.AssignedToUserIds));
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Read")]
    public async Task Test12_ViewerCanReadTodos_Success()
    {
        // Arrange - Create a todo as admin
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Visible to all",
            Description = "Everyone can read this",
            AssignedToUserIds = new List<int> { _editor1UserId }
        };

        await _client.PostAsJsonAsync("/api/todo", createTodoRequest);

        // Act - Get todos as viewer
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _viewerToken);
        var response = await _client.GetAsync("/api/todo");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var todos = await response.Content.ReadFromJsonAsync<List<TodoResponse>>();
        Assert.NotNull(todos);
        Assert.NotEmpty(todos);
    }

    [Fact]
    [Trait("Category", "Todo")]
    [Trait("Operation", "Create")]
    public async Task Test13_CreateTodo_WithInvalidUser_ShouldFail()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createTodoRequest = new CreateTodoRequest
        {
            Title = "Invalid assignment",
            Description = "Assigned to non-existent user",
            AssignedToUserIds = new List<int> { 99999 }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/todo", createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
