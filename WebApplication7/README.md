# Multi-Tenant SaaS Application with ASP.NET Core

A complete multi-tenant Software-as-a-Service (SaaS) application built with ASP.NET Core 10.0 and SQLite, featuring database-per-tenant architecture, JWT authentication, and role-based authorization.

## Features

### 🏢 Multi-Tenancy
- **Separate Database Per Tenant**: Each tenant (customer/company) gets their own isolated SQLite database
- **Tenant Provisioning**: Automated tenant creation with database initialization
- **Data Isolation**: Complete data isolation between tenants for security and compliance

### 🔐 Authentication & Authorization
- **JWT Token-Based Authentication**: Secure token-based authentication with tenant context
- **Role-Based Access Control (RBAC)**: Four distinct roles with different permission levels
- **Tenant Context Middleware**: Automatic tenant identification from JWT tokens

### 👥 Role System

#### System-Level Role
- **SystemAdmin**: Global administrator who manages the entire SaaS platform
  - Create and manage tenants
  - System-wide configurations
  - Tenant onboarding

#### Tenant-Scoped Roles
- **TenantAdmin**: Full control within their specific tenant
  - User management (create, view, manage users)
  - Full access to all features
  - Tenant settings management
  
- **TenantEditor**: Content management role
  - Create, edit, and manage todos
  - View users
  - Cannot manage users or tenant settings
  
- **TenantViewer**: Read-only access
  - View todos
  - View users
  - Cannot create, edit, or delete anything

### ✅ Todo Management
- Create todos with title, description, and due dates
- Assign todos to one or more users
- Track completion status
- View all todos or filter by assignments
- Full CRUD operations with role-based permissions

## Architecture

### Database Structure

#### Master Database (`master.db`)
Stores global data:
- Tenant information and connection strings
- System admin users
- Global roles

#### Tenant Databases (`Databases/tenant_*.db`)
Each tenant has their own database containing:
- Tenant-specific users
- User roles within the tenant
- Todo items
- Todo assignments

### Project Structure

```
WebApplication7/
├── Controllers/
│   ├── AuthController.cs       # Authentication endpoints
│   ├── TenantController.cs     # Tenant management (SystemAdmin)
│   ├── UserController.cs       # User management (TenantAdmin)
│   └── TodoController.cs       # Todo CRUD operations
├── Models/
│   ├── Tenant.cs              # Tenant entity
│   ├── User.cs                # User entity
│   ├── Role.cs                # Role entity
│   ├── UserRole.cs            # User-Role mapping
│   ├── TodoItem.cs            # Todo entity
│   └── TodoAssignment.cs      # Todo-User assignment
├── Data/
│   ├── MasterDbContext.cs     # Master database context
│   └── TenantDbContext.cs     # Tenant database context
├── Services/
│   ├── TenantService.cs       # Tenant operations
│   ├── TenantDbContextFactory.cs  # Tenant DB factory
│   └── JwtService.cs          # JWT token generation
├── DTOs/
│   └── ApiModels.cs           # Request/Response models
├── Middleware/
│   └── TenantContextMiddleware.cs  # Tenant context extraction
├── Authorization/
│   └── TenantAuthorizationHandler.cs  # Custom authorization
└── Program.cs                 # Application startup

WebApplication7.Tests/
├── CustomWebApplicationFactory.cs  # Test infrastructure
├── TenantIntegrationTests.cs      # Tenant CRUD tests
├── UserManagementTests.cs         # User CRUD tests
├── TodoManagementTests.cs         # Todo CRUD tests
└── README.md                      # Test documentation
```

## Getting Started

### Prerequisites
- .NET 10 SDK
- Visual Studio 2022 or Visual Studio Code

### Installation

1. Clone the repository
2. Restore dependencies:
```bash
dotnet restore
```

3. Run the application:
```bash
dotnet run --project WebApplication7
```

The API will be available at `https://localhost:7050`

### Initial Setup

The application automatically:
- Creates the master database on first run
- Seeds default roles (SystemAdmin, TenantAdmin, TenantEditor, TenantViewer)
- Creates a default System Admin user (for testing)

**Default System Admin Credentials** (for development):
- Email: `systemadmin@test.com`
- Password: `Admin@123`

⚠️ **IMPORTANT**: Change or remove these default credentials in production!

## API Endpoints

### Authentication

#### Login
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "password",
  "tenantId": 1  // null for SystemAdmin
}
```

### Tenant Management (SystemAdmin Only)

#### Create Tenant
```http
POST /api/tenant
Authorization: Bearer {token}
Content-Type: application/json

{
  "tenantName": "Acme Corporation",
  "adminEmail": "admin@acme.com",
  "adminPassword": "Admin@123",
  "adminFirstName": "John",
  "adminLastName": "Doe"
}
```

#### Get All Tenants
```http
GET /api/tenant
Authorization: Bearer {token}
```

#### Get Tenant By ID
```http
GET /api/tenant/{id}
Authorization: Bearer {token}
```

### User Management (TenantAdmin Only)

#### Create User
```http
POST /api/user
Authorization: Bearer {token}
Content-Type: application/json

{
  "email": "user@company.com",
  "password": "Password@123",
  "firstName": "Jane",
  "lastName": "Smith",
  "roles": ["TenantEditor"]
}
```

#### Get All Users
```http
GET /api/user
Authorization: Bearer {token}
```

#### Get User By ID
```http
GET /api/user/{id}
Authorization: Bearer {token}
```

### Todo Management

#### Create Todo (Admin/Editor)
```http
POST /api/todo
Authorization: Bearer {token}
Content-Type: application/json

{
  "title": "Complete project documentation",
  "description": "Write comprehensive docs",
  "dueDate": "2026-12-31T23:59:59Z",
  "assignedToUserIds": [1, 2]
}
```

#### Get All Todos
```http
GET /api/todo
Authorization: Bearer {token}
```

#### Get My Assigned Todos
```http
GET /api/todo/my-todos
Authorization: Bearer {token}
```

#### Update Todo (Admin/Editor)
```http
PUT /api/todo/{id}
Authorization: Bearer {token}
Content-Type: application/json

{
  "title": "Updated title",
  "isCompleted": true,
  "assignedToUserIds": [1]
}
```

#### Delete Todo (Admin/Editor)
```http
DELETE /api/todo/{id}
Authorization: Bearer {token}
```

## Testing

### Run All Tests
```bash
dotnet test WebApplication7.Tests
```

### Run Specific Test Categories
```bash
# Tenant tests
dotnet test --filter "Category=Tenant"

# User tests
dotnet test --filter "Category=User"

# Todo tests
dotnet test --filter "Category=Todo"

# Authentication tests
dotnet test --filter "Category=Auth"
```

See [Test README](WebApplication7.Tests/README.md) for detailed test documentation.

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "MasterDatabase": "Data Source=master.db"
  },
  "Jwt": {
    "Key": "YourSuperSecretKeyThatIsAtLeast32CharactersLongForSecurity!",
    "Issuer": "MultiTenantSaaS",
    "Audience": "MultiTenantSaaSUsers"
  }
}
```

⚠️ **Security Notes**:
- Change the JWT Key in production
- Use environment variables for sensitive data
- Consider using Azure Key Vault or similar for production secrets

## Security Best Practices Implemented

1. **Password Hashing**: BCrypt for secure password storage
2. **JWT Tokens**: Short-lived tokens with tenant context
3. **Role-Based Access**: Fine-grained permission control
4. **Tenant Isolation**: Separate databases prevent data leakage
5. **Input Validation**: Request validation on all endpoints
6. **Authorization Checks**: Every request verifies tenant context

## Workflow Example

### Complete Tenant Onboarding Flow

1. **System Admin Creates Tenant**
   ```
   POST /api/tenant
   → Creates tenant record in master DB
   → Creates new SQLite database for tenant
   → Initializes tenant database schema
   → Creates tenant admin user
   ```

2. **Tenant Admin Logs In**
   ```
   POST /api/auth/login (with tenantId)
   → Validates credentials in tenant DB
   → Returns JWT with tenant context
   ```

3. **Tenant Admin Creates Users**
   ```
   POST /api/user
   → Creates users with roles in tenant DB
   → Users can login to the tenant
   ```

4. **Users Manage Todos**
   ```
   POST /api/todo
   → Creates todo in tenant DB
   → Assigns to one or more users
   → Users can view, edit, complete todos
   ```

## Database Locations

- **Master Database**: `master.db` (in project root)
- **Tenant Databases**: `Databases/tenant_*.db` (auto-created)

## Troubleshooting

### Database Connection Issues
- Ensure the Databases folder has write permissions
- Check that SQLite is properly installed

### JWT Token Issues
- Verify the JWT Key is at least 32 characters
- Check token expiration (default 8 hours)
- Ensure Authorization header format: `Bearer {token}`

### Tenant Context Issues
- Verify tenantId is included in JWT token
- Check middleware order in Program.cs
- Ensure user is logging in with correct tenantId

## Future Enhancements

- [ ] Tenant-specific configuration settings
- [ ] Billing and subscription management
- [ ] Audit logging
- [ ] Tenant analytics dashboard
- [ ] Export/import functionality
- [ ] Multi-factor authentication
- [ ] Email notifications
- [ ] File attachments for todos
- [ ] Comments and collaboration features

## License

This is a demonstration project for educational purposes.

## Support

For issues and questions, please create an issue in the repository.
