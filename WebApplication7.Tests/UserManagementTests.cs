using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WebApplication7.DTOs;
using Xunit;

namespace WebApplication7.Tests;

[Collection("Sequential")]
public class UserManagementTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private string? _systemAdminToken;
    private string? _tenantAdminToken;
    private int _tenantId;

    public UserManagementTests(CustomWebApplicationFactory factory)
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
        _systemAdminToken = systemLoginResult!.Token;

        // Create a tenant
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Tech Solutions Inc {Guid.NewGuid():N}",
            AdminEmail = $"admin{Guid.NewGuid():N}@techsolutions.com",
            AdminPassword = "Tech@123",
            AdminFirstName = "Alice",
            AdminLastName = "Johnson"
        };

        var tenantResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        if (!tenantResponse.IsSuccessStatusCode)
        {
            var error = await tenantResponse.Content.ReadAsStringAsync();
            throw new Exception($"Tenant creation failed: {error}");
        }

        var tenantResult = await tenantResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        _tenantId = tenantResult!.TenantId;

        // Wait a moment for tenant database to be fully initialized
        await Task.Delay(200);

        // Login as Tenant Admin
        var tenantLoginRequest = new LoginRequest
        {
            Email = createTenantRequest.AdminEmail,
            Password = "Tech@123",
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
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Create")]
    public async Task Test01_CreateUser_AsTenantAdmin_Success()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createUserRequest = new CreateUserRequest
        {
            Email = "editor@techsolutions.com",
            Password = "Editor@123",
            FirstName = "Bob",
            LastName = "Smith",
            Roles = new List<string> { "TenantEditor" }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/user", createUserRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.Equal("editor@techsolutions.com", result.Email);
        Assert.Equal("Bob", result.FirstName);
        Assert.Equal("Smith", result.LastName);
        Assert.Contains("TenantEditor", result.Roles);
        Assert.True(result.IsActive);
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Create")]
    public async Task Test02_CreateMultipleUsers_WithDifferentRoles_Success()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var users = new[]
        {
            new CreateUserRequest
            {
                Email = "editor1@techsolutions.com",
                Password = "Editor@123",
                FirstName = "Editor",
                LastName = "One",
                Roles = new List<string> { "TenantEditor" }
            },
            new CreateUserRequest
            {
                Email = "editor2@techsolutions.com",
                Password = "Editor@123",
                FirstName = "Editor",
                LastName = "Two",
                Roles = new List<string> { "TenantEditor" }
            },
            new CreateUserRequest
            {
                Email = "viewer@techsolutions.com",
                Password = "Viewer@123",
                FirstName = "View",
                LastName = "Only",
                Roles = new List<string> { "TenantViewer" }
            }
        };

        // Act & Assert
        foreach (var userRequest in users)
        {
            var response = await _client.PostAsJsonAsync("/api/user", userRequest);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<UserResponse>();
            Assert.NotNull(result);
            Assert.Equal(userRequest.Email, result.Email);
        }
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Create")]
    public async Task Test03_CreateUser_DuplicateEmail_ShouldFail()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createUserRequest = new CreateUserRequest
        {
            Email = "duplicate@techsolutions.com",
            Password = "User@123",
            FirstName = "First",
            LastName = "User",
            Roles = new List<string> { "TenantEditor" }
        };

        // Create first user
        await _client.PostAsJsonAsync("/api/user", createUserRequest);

        // Act - Try to create duplicate
        var response = await _client.PostAsJsonAsync("/api/user", createUserRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Read")]
    public async Task Test04_GetAllUsers_Success()
    {
        // Arrange - Create some users first
        await Test02_CreateMultipleUsers_WithDifferentRoles_Success();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        // Act
        var response = await _client.GetAsync("/api/user");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var users = await response.Content.ReadFromJsonAsync<List<UserResponse>>();
        Assert.NotNull(users);
        Assert.True(users.Count >= 4); // Admin + 3 created users
        Assert.Contains(users, u => u.Email == "viewer@techsolutions.com");
        Assert.Contains(users, u => u.Email == "editor1@techsolutions.com");
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Read")]
    public async Task Test05_GetUserById_Success()
    {
        // Arrange - Create a user first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createUserRequest = new CreateUserRequest
        {
            Email = "test@techsolutions.com",
            Password = "Test@123",
            FirstName = "Test",
            LastName = "User",
            Roles = new List<string> { "TenantEditor" }
        };

        var createResponse = await _client.PostAsJsonAsync("/api/user", createUserRequest);
        var createdUser = await createResponse.Content.ReadFromJsonAsync<UserResponse>();

        // Act
        var response = await _client.GetAsync($"/api/user/{createdUser!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Equal(createdUser.Id, user.Id);
        Assert.Equal("test@techsolutions.com", user.Email);
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Read")]
    public async Task Test06_GetUserById_NotFound_ShouldFail()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        // Act
        var response = await _client.GetAsync("/api/user/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Auth")]
    [Trait("Operation", "Login")]
    public async Task Test07_CreatedUserCanLogin_Success()
    {
        // Arrange - Create a user first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createUserRequest = new CreateUserRequest
        {
            Email = "logintest@techsolutions.com",
            Password = "Login@123",
            FirstName = "Login",
            LastName = "Test",
            Roles = new List<string> { "TenantEditor" }
        };

        await _client.PostAsJsonAsync("/api/user", createUserRequest);

        // Clear authorization for login
        _client.DefaultRequestHeaders.Authorization = null;

        var loginRequest = new LoginRequest
        {
            Email = "logintest@techsolutions.com",
            Password = "Login@123",
            TenantId = _tenantId
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginResult);
        Assert.NotEmpty(loginResult.Token);
        Assert.Contains("TenantEditor", loginResult.Roles);
    }

    [Fact]
    [Trait("Category", "User")]
    [Trait("Operation", "Authorization")]
    public async Task Test08_EditorCannotCreateUsers_ShouldFail()
    {
        // Arrange - Create an editor user and get their token
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tenantAdminToken);

        var createEditorRequest = new CreateUserRequest
        {
            Email = "editor.limited@techsolutions.com",
            Password = "Editor@123",
            FirstName = "Limited",
            LastName = "Editor",
            Roles = new List<string> { "TenantEditor" }
        };

        await _client.PostAsJsonAsync("/api/user", createEditorRequest);

        // Login as editor
        _client.DefaultRequestHeaders.Authorization = null;
        var editorLoginRequest = new LoginRequest
        {
            Email = "editor.limited@techsolutions.com",
            Password = "Editor@123",
            TenantId = _tenantId
        };

        var editorLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", editorLoginRequest);
        var editorLoginResult = await editorLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        // Try to create a user as editor
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", editorLoginResult!.Token);

        var newUserRequest = new CreateUserRequest
        {
            Email = "shouldfail@techsolutions.com",
            Password = "Fail@123",
            FirstName = "Should",
            LastName = "Fail",
            Roles = new List<string> { "TenantViewer" }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/user", newUserRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
