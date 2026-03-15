# Manual API Testing Guide

This guide will help you manually test the Multi-Tenant SaaS API using the `WebApplication7.http` file.

## Prerequisites

1. **Start the Application**: Press `F5` or run `dotnet run --project WebApplication7`
2. **Wait for startup message**: You should see "✅ System Admin seeded: systemadmin@test.com / Admin@123"
3. **Note the URL**: The application typically runs at `https://localhost:7252` (or check the console output)

## Default Credentials

### System Admin (Pre-seeded)
- **Email**: `systemadmin@test.com`
- **Password**: `Admin@123`
- **Role**: SystemAdmin (can create and manage tenants)

## Step-by-Step Testing Guide

### Step 1: Login as System Admin

1. Open `WebApplication7.http` file in Visual Studio
2. Click on "Send request" above the **System Admin Login** request
3. Copy the `token` value from the response
4. Paste it into the `@SystemAdminToken` variable at the top of the file

**Example Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "email": "systemadmin@test.com",
  "firstName": "System",
  "lastName": "Admin",
  "tenantId": null,
  "roles": ["SystemAdmin"]
}
```

### Step 2: Create a Tenant

1. Ensure `@SystemAdminToken` is set from Step 1
2. Click "Send request" above **Create Tenant**
3. Copy the `tenantId` value from the response
4. Paste it into the `@TenantId` variable at the top of the file

**Example Response:**
```json
{
  "tenantId": 1,
  "tenantName": "Demo Company Inc",
  "message": "Tenant created successfully with admin user"
}
```

### Step 3: Login as Tenant Admin

1. Ensure `@TenantId` is set from Step 2
2. Click "Send request" above **Tenant Admin Login**
3. Copy the `token` value from the response
4. Paste it into the `@TenantAdminToken` variable at the top of the file

**Example Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "email": "admin@democompany.com",
  "firstName": "Demo",
  "lastName": "Admin",
  "tenantId": 1,
  "roles": ["TenantAdmin"]
}
```

### Step 4: Create Users (Tenant Admin)

Now you can create users within your tenant:

1. **Create an Editor**:
   - Send the "Create User (Tenant Admin Only)" request
   - This creates a user with email `editor@democompany.com`

2. **Create a Viewer**:
   - Send the "Create Another User" request
   - This creates a user with email `viewer@democompany.com`

### Step 5: Manage Todos

1. **Create a Todo**: Send "Create Todo" request
2. **View All Todos**: Send "Get All Todos" request
3. **View Specific Todo**: Send "Get Todo By ID" request
4. **Update Todo**: Send "Update Todo" request
5. **Delete Todo**: Send "Delete Todo" request

## Workflow Diagram

```
┌─────────────────────────────────────────────────────────┐
│  1. Login as System Admin                               │
│     → Get system admin token                            │
└─────────────────────────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────┐
│  2. Create Tenant                                       │
│     → Get tenant ID                                     │
│     → Tenant database created automatically             │
└─────────────────────────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────┐
│  3. Login as Tenant Admin                               │
│     → Get tenant admin token                            │
└─────────────────────────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────┐
│  4. Create Users (Editors, Viewers)                     │
│     → Users can now login to tenant                     │
└─────────────────────────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────┐
│  5. Manage Todos                                        │
│     → Create, Read, Update, Delete todos                │
│     → Assign to multiple users                          │
└─────────────────────────────────────────────────────────┘
```

## Testing Different Roles

### System Admin Can:
✅ Create tenants  
✅ View all tenants  
✅ Manage system-wide settings  
❌ Cannot access tenant-specific data directly  

### Tenant Admin Can:
✅ Create/manage users within their tenant  
✅ Create/edit/delete todos  
✅ Assign todos to users  
✅ Manage tenant settings  

### Tenant Editor Can:
✅ Create/edit todos  
✅ View users  
❌ Cannot create users  
❌ Cannot delete todos  

### Tenant Viewer Can:
✅ View todos  
✅ View users  
❌ Cannot create/edit/delete anything  

## Testing Role Permissions

The HTTP file includes test scenarios at the bottom:

1. **Test Duplicate Tenant**: Try to create a tenant with an existing name (should fail)
2. **Test Unauthorized User Creation**: Try to create a user without proper role (should fail)
3. **Test Unauthorized Access**: Try to access without a token (should fail)

## Troubleshooting

### "Unauthorized" Error
- Make sure you've copied the token correctly
- Check that the token is pasted in the correct variable
- Tokens expire after 8 hours - re-login if needed

### "Tenant not found" Error
- Make sure you've set the `@TenantId` variable
- Check that the tenant was created successfully

### "Connection refused" or "Cannot connect"
- Make sure the application is running
- Check the port number matches in the HTTP file
- Verify HTTPS is enabled (you might get SSL warnings in development)

### "Forbidden" Error
- Check you're using the correct token for the operation
- System Admin operations require `@SystemAdminToken`
- Tenant operations require `@TenantAdminToken`

## Database Locations

- **Master Database**: `master.db` (in project root)
- **Tenant Databases**: `Databases/tenant_*.db` (created automatically per tenant)

## Resetting Everything

To start fresh:

1. Stop the application
2. Delete `master.db`
3. Delete the `Databases` folder
4. Restart the application
5. System Admin will be re-seeded automatically

## Example Complete Flow

Here's a complete example workflow:

```http
1. POST /api/auth/login 
   → Email: systemadmin@test.com, Password: Admin@123, TenantId: null
   → Save token as @SystemAdminToken

2. POST /api/tenant
   → Create "Acme Corp" with admin@acme.com
   → Save tenantId as @TenantId

3. POST /api/auth/login
   → Email: admin@acme.com, Password: Acme@123, TenantId: 1
   → Save token as @TenantAdminToken

4. POST /api/user
   → Create editor@acme.com with TenantEditor role

5. POST /api/todo
   → Create "Complete documentation" assigned to user 1 and 2

6. GET /api/todo
   → View all todos in the tenant

7. PUT /api/todo/1
   → Mark as completed

8. GET /api/todo/my-todos
   → View only my assigned todos
```

## Next Steps

- Review the [main README](../README.md) for API documentation
- Check the [test README](../WebApplication7.Tests/README.md) for automated test details
- Deploy to production following security best practices

---

**Happy Testing!** 🚀

If you encounter issues, check the console output for detailed error messages and SQL queries.
