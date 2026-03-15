# Multi-Tenant SaaS Application - Integration Tests

This test project contains comprehensive integration tests for the multi-tenant SaaS application with separate SQLite databases per tenant.

## Test Structure

The test suite is organized into three main test classes:

### 1. TenantIntegrationTests
Tests tenant management and system-level operations:
- **Test01_CreateTenant_Success**: Creates a new tenant with admin user
- **Test02_GetAllTenants_Success**: Retrieves all tenants
- **Test03_GetTenantById_Success**: Gets a specific tenant by ID
- **Test04_CreateTenant_DuplicateName_ShouldFail**: Validates duplicate tenant prevention
- **Test05_TenantAdminLogin_Success**: Tests tenant admin authentication
- **Test06_TenantAdminLogin_WrongPassword_ShouldFail**: Tests failed authentication
- **Test07_AccessTenantEndpoint_WithoutAuth_ShouldFail**: Tests unauthorized access
- **Test08_CreateTenant_WithTenantAdminToken_ShouldFail**: Tests role-based authorization

### 2. UserManagementTests
Tests user CRUD operations within a tenant:
- **Test01_CreateUser_AsTenantAdmin_Success**: Creates a user with TenantAdmin role
- **Test02_CreateMultipleUsers_WithDifferentRoles_Success**: Creates users with different roles (Editor, Viewer)
- **Test03_CreateUser_DuplicateEmail_ShouldFail**: Validates duplicate user prevention
- **Test04_GetAllUsers_Success**: Retrieves all users in a tenant
- **Test05_GetUserById_Success**: Gets a specific user by ID
- **Test06_GetUserById_NotFound_ShouldFail**: Tests 404 response for non-existent user
- **Test07_CreatedUserCanLogin_Success**: Tests that newly created users can login
- **Test08_EditorCannotCreateUsers_ShouldFail**: Validates role-based authorization

### 3. TodoManagementTests
Tests todo item CRUD operations with assignments:
- **Test01_CreateTodo_AsAdmin_Success**: Creates a todo with single assignment
- **Test02_CreateTodo_WithMultipleAssignees_Success**: Creates a todo assigned to multiple users
- **Test03_CreateTodo_AsViewer_ShouldFail**: Tests viewer role restrictions
- **Test04_GetAllTodos_Success**: Retrieves all todos in a tenant
- **Test05_GetTodoById_Success**: Gets a specific todo by ID
- **Test06_UpdateTodo_AsEditor_Success**: Updates todo properties
- **Test07_UpdateTodoAssignments_Success**: Reassigns todos to different users
- **Test08_UpdateTodo_AsViewer_ShouldFail**: Tests viewer role update restrictions
- **Test09_DeleteTodo_AsAdmin_Success**: Deletes a todo as admin
- **Test10_DeleteTodo_AsViewer_ShouldFail**: Tests viewer role delete restrictions
- **Test11_GetMyTodos_OnlyShowsAssignedTodos**: Tests filtering of assigned todos
- **Test12_ViewerCanReadTodos_Success**: Validates viewer can read todos
- **Test13_CreateTodo_WithInvalidUser_ShouldFail**: Tests validation of user assignments

## Test Credentials

### System Admin (Global)
- **Email**: systemadmin@test.com
- **Password**: Admin@123
- **Role**: SystemAdmin
- **Purpose**: Create and manage tenants

### Tenant-Specific Users (Created per test)
Each test class creates its own tenant with the following pattern:

#### TenantIntegrationTests
- **Tenant**: Acme Corporation
- **Admin Email**: admin@acme.com
- **Admin Password**: Acme@123

#### UserManagementTests
- **Tenant**: Tech Solutions Inc
- **Admin Email**: admin@techsolutions.com
- **Admin Password**: Tech@123
- **Additional Users**:
  - editor@techsolutions.com (TenantEditor)
  - viewer@techsolutions.com (TenantViewer)

#### TodoManagementTests
- **Tenant**: Project Management Co
- **Admin Email**: admin@projectmgmt.com
- **Admin Password**: Admin@123
- **Additional Users**:
  - editor1@projectmgmt.com (TenantEditor)
  - editor2@projectmgmt.com (TenantEditor)
  - viewer@projectmgmt.com (TenantViewer)

## Running the Tests

### Run all tests
```bash
dotnet test WebApplication7.Tests
```

### Run tests by category
```bash
# Run only Tenant tests
dotnet test WebApplication7.Tests --filter "Category=Tenant"

# Run only User tests
dotnet test WebApplication7.Tests --filter "Category=User"

# Run only Todo tests
dotnet test WebApplication7.Tests --filter "Category=Todo"

# Run only Auth tests
dotnet test WebApplication7.Tests --filter "Category=Auth"
```

### Run tests by operation
```bash
# Run only Create operations
dotnet test WebApplication7.Tests --filter "Operation=Create"

# Run only Read operations
dotnet test WebApplication7.Tests --filter "Operation=Read"

# Run only Update operations
dotnet test WebApplication7.Tests --filter "Operation=Update"

# Run only Delete operations
dotnet test WebApplication7.Tests --filter "Operation=Delete"
```

### Run specific test class
```bash
dotnet test WebApplication7.Tests --filter "FullyQualifiedName~TenantIntegrationTests"
dotnet test WebApplication7.Tests --filter "FullyQualifiedName~UserManagementTests"
dotnet test WebApplication7.Tests --filter "FullyQualifiedName~TodoManagementTests"
```

## Test Flow Example

### Complete Workflow Test
The tests demonstrate a complete multi-tenant workflow:

1. **System Admin Login**: Authenticate as system administrator
2. **Create Tenant**: System admin creates a new tenant organization
3. **Tenant Database Creation**: Separate SQLite database is created automatically
4. **Tenant Admin Login**: Tenant admin can now login to their tenant
5. **User Management**: Tenant admin creates users (Editors, Viewers)
6. **Todo Management**: Users create, read, update, and delete todos
7. **Role-Based Access**: Different roles have different permissions
8. **Multi-Assignment**: Todos can be assigned to multiple users
9. **Personal View**: Users can see only their assigned todos

## Test Database Cleanup

The test infrastructure automatically:
- Creates a test master database (test_master.db)
- Creates separate tenant databases in the Databases folder
- Cleans up all databases after test completion

## Authorization Testing

Tests verify the role-based authorization:

### SystemAdmin Role
- Can create tenants
- Can view all tenants
- Cannot access tenant-specific data directly

### TenantAdmin Role
- Full control within their tenant
- Can create/manage users
- Can create/edit/delete todos
- Cannot access other tenants' data

### TenantEditor Role
- Can create/edit todos
- Can view users
- Cannot create users
- Cannot delete users

### TenantViewer Role
- Read-only access to todos
- Can view users
- Cannot create/edit/delete anything

## Best Practices Demonstrated

1. **Tenant Isolation**: Each test ensures data isolation between tenants
2. **Authentication**: JWT tokens with tenant context
3. **Authorization**: Role-based access control (RBAC)
4. **Validation**: Input validation and error handling
5. **Database Per Tenant**: Separate SQLite database for each tenant
6. **Clean Testing**: Each test is independent and self-contained
