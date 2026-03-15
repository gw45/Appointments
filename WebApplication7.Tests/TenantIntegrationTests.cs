using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WebApplication7.DTOs;
using Xunit;

namespace WebApplication7.Tests;

[Collection("Sequential")]
public class TenantIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private string? _systemAdminToken;
    private string? _tenantAdminToken;
    private int _tenantId;

    public TenantIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        // Give the database a moment to initialize
        await Task.Delay(100);

        // Login as System Admin
        var loginRequest = new LoginRequest
        {
            Email = "systemadmin@test.com",
            Password = "Admin@123",
            TenantId = null
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        if (!loginResponse.IsSuccessStatusCode)
        {
            var error = await loginResponse.Content.ReadAsStringAsync();
            throw new Exception($"System Admin login failed: {error}");
        }

        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginResult);
        _systemAdminToken = loginResult.Token;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Tenant")]
    [Trait("Operation", "Create")]
    public async Task Test01_CreateTenant_Success()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = "Acme Corporation",
            AdminEmail = "admin@acme.com",
            AdminPassword = "Acme@123",
            AdminFirstName = "John",
            AdminLastName = "Doe"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CreateTenantResponse>();
        Assert.NotNull(result);
        Assert.True(result.TenantId > 0);
        Assert.Equal("Acme Corporation", result.TenantName);
        Assert.Contains("successfully", result.Message);

        _tenantId = result.TenantId;
    }

    [Fact]
    [Trait("Category", "Tenant")]
    [Trait("Operation", "Read")]
    public async Task Test02_GetAllTenants_Success()
    {
        // Arrange - Create a tenant first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Company For GetAll {Guid.NewGuid():N}",
            AdminEmail = $"admin{Guid.NewGuid():N}@getall.com",
            AdminPassword = "Test@123",
            AdminFirstName = "Test",
            AdminLastName = "Admin"
        };

        await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);

        // Act
        var response = await _client.GetAsync("/api/tenant");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tenants = await response.Content.ReadFromJsonAsync<List<Models.Tenant>>();
        Assert.NotNull(tenants);
        Assert.NotEmpty(tenants);
    }

    [Fact]
    [Trait("Category", "Tenant")]
    [Trait("Operation", "Read")]
    public async Task Test03_GetTenantById_Success()
    {
        // Arrange - Create a tenant first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Company For GetById {Guid.NewGuid():N}",
            AdminEmail = $"admin{Guid.NewGuid():N}@getbyid.com",
            AdminPassword = "Test@123",
            AdminFirstName = "Test",
            AdminLastName = "Admin"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        var tenantId = createResult!.TenantId;

        // Act
        var response = await _client.GetAsync($"/api/tenant/{tenantId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tenant = await response.Content.ReadFromJsonAsync<Models.Tenant>();
        Assert.NotNull(tenant);
        Assert.Equal(tenantId, tenant.Id);
    }

    [Fact]
    [Trait("Category", "Tenant")]
    [Trait("Operation", "Create")]
    public async Task Test04_CreateTenant_DuplicateName_ShouldFail()
    {
        // Arrange - Create a tenant first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var tenantName = $"Duplicate Test Company {Guid.NewGuid():N}";
        var firstTenantRequest = new CreateTenantRequest
        {
            TenantName = tenantName,
            AdminEmail = $"admin1{Guid.NewGuid():N}@duplicate.com",
            AdminPassword = "Test@123",
            AdminFirstName = "First",
            AdminLastName = "Admin"
        };

        await _client.PostAsJsonAsync("/api/tenant", firstTenantRequest);

        var duplicateTenantRequest = new CreateTenantRequest
        {
            TenantName = tenantName,
            AdminEmail = $"admin2{Guid.NewGuid():N}@duplicate.com",
            AdminPassword = "Test@123",
            AdminFirstName = "Second",
            AdminLastName = "Admin"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/tenant", duplicateTenantRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Auth")]
    [Trait("Operation", "Login")]
    public async Task Test05_TenantAdminLogin_Success()
    {
        // Arrange - Create a tenant first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var adminEmail = $"admin{Guid.NewGuid():N}@logintest.com";
        var adminPassword = "Test@123";

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Login Test Company {Guid.NewGuid():N}",
            AdminEmail = adminEmail,
            AdminPassword = adminPassword,
            AdminFirstName = "Test",
            AdminLastName = "Admin"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        var tenantId = createResult!.TenantId;

        await Task.Delay(200);

        var loginRequest = new LoginRequest
        {
            Email = adminEmail,
            Password = adminPassword,
            TenantId = tenantId
        };

        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginResult);
        Assert.NotEmpty(loginResult.Token);
        Assert.Equal(adminEmail, loginResult.Email);
        Assert.Equal(tenantId, loginResult.TenantId);
        Assert.Contains("TenantAdmin", loginResult.Roles);
    }

    [Fact]
    [Trait("Category", "Auth")]
    [Trait("Operation", "Login")]
    public async Task Test06_TenantAdminLogin_WrongPassword_ShouldFail()
    {
        // Arrange - Create a tenant first
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var adminEmail = $"admin{Guid.NewGuid():N}@wrongpwtest.com";

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Wrong Password Test {Guid.NewGuid():N}",
            AdminEmail = adminEmail,
            AdminPassword = "CorrectPassword@123",
            AdminFirstName = "Test",
            AdminLastName = "Admin"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        var tenantId = createResult!.TenantId;

        await Task.Delay(200);

        var loginRequest = new LoginRequest
        {
            Email = adminEmail,
            Password = "WrongPassword",
            TenantId = tenantId
        };

        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Auth")]
    [Trait("Operation", "Authorization")]
    public async Task Test07_AccessTenantEndpoint_WithoutAuth_ShouldFail()
    {
        // Arrange - Clear authorization header
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync("/api/tenant");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Category", "Auth")]
    [Trait("Operation", "Authorization")]
    public async Task Test08_CreateTenant_WithTenantAdminToken_ShouldFail()
    {
        // Arrange - Create a tenant and get tenant admin token
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _systemAdminToken);

        var adminEmail = $"admin{Guid.NewGuid():N}@forbiddentest.com";
        var adminPassword = "Test@123";

        var createTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Forbidden Test Company {Guid.NewGuid():N}",
            AdminEmail = adminEmail,
            AdminPassword = adminPassword,
            AdminFirstName = "Test",
            AdminLastName = "Admin"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/tenant", createTenantRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateTenantResponse>();
        var tenantId = createResult!.TenantId;

        await Task.Delay(200);

        // Login as tenant admin
        _client.DefaultRequestHeaders.Authorization = null;
        var loginRequest = new LoginRequest
        {
            Email = adminEmail,
            Password = adminPassword,
            TenantId = tenantId
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        // Try to create another tenant as tenant admin
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResult!.Token);

        var newTenantRequest = new CreateTenantRequest
        {
            TenantName = $"Should Fail {Guid.NewGuid():N}",
            AdminEmail = $"admin{Guid.NewGuid():N}@shouldfail.com",
            AdminPassword = "Test@123",
            AdminFirstName = "Should",
            AdminLastName = "Fail"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/tenant", newTenantRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
