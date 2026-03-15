using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WebApplication7.Authorization;
using WebApplication7.Data;
using WebApplication7.Middleware;
using WebApplication7.Services;

namespace WebApplication7
{
	public partial class Program
	{
		public static void Main(string[] args)
		{
			var builder = WebApplication.CreateBuilder(args);

			// Add Database Contexts
			builder.Services.AddDbContext<MasterDbContext>(options =>
				options.UseSqlite(builder.Configuration.GetConnectionString("MasterDatabase")));

			// Add Services
			builder.Services.AddScoped<ITenantService, TenantService>();
			builder.Services.AddScoped<ITenantDbContextFactory, TenantDbContextFactory>();
			builder.Services.AddScoped<IJwtService, JwtService>();

			// Add JWT Authentication
			var jwtKey = builder.Configuration["Jwt:Key"];
			var jwtIssuer = builder.Configuration["Jwt:Issuer"];
			var jwtAudience = builder.Configuration["Jwt:Audience"];

			builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
				.AddJwtBearer(options =>
				{
					options.TokenValidationParameters = new TokenValidationParameters
					{
						ValidateIssuer = true,
						ValidateAudience = true,
						ValidateLifetime = true,
						ValidateIssuerSigningKey = true,
						ValidIssuer = jwtIssuer,
						ValidAudience = jwtAudience,
						IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!))
					};
				});

			// Add Authorization
			builder.Services.AddAuthorization();
			builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, TenantAuthorizationHandler>();

			// Add Controllers
			builder.Services.AddControllers();

			// Add OpenAPI
			builder.Services.AddOpenApi();

			var app = builder.Build();

			// Initialize master database and seed data
			using (var scope = app.Services.CreateScope())
			{
				var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
				masterDb.Database.EnsureCreated();

				// Seed System Admin if not exists (for development/testing)
				SeedSystemAdmin(masterDb);
			}

			// Configure the HTTP request pipeline.
			if (app.Environment.IsDevelopment())
			{
				app.MapOpenApi();
			}

			app.UseHttpsRedirection();

			app.UseAuthentication();
			app.UseAuthorization();
			app.UseTenantContext();

			app.MapControllers();

			app.Run();
		}

		private static void SeedSystemAdmin(MasterDbContext context)
		{
			// Check if system admin already exists
			var systemAdminRole = context.Roles.FirstOrDefault(r => r.Name == "SystemAdmin");
			if (systemAdminRole == null)
			{
				return;
			}

			var existingAdmin = context.Users
				.FirstOrDefault(u => u.Email == "systemadmin@test.com" && u.TenantId == null);

			if (existingAdmin != null)
			{
				return; // System admin already exists
			}

			// Create system admin user
			var adminUser = new Models.User
			{
				Email = "systemadmin@test.com",
				PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
				FirstName = "System",
				LastName = "Admin",
				CreatedAt = DateTime.UtcNow,
				IsActive = true,
				TenantId = null
			};

			context.Users.Add(adminUser);
			context.SaveChanges();

			var userRole = new Models.UserRole
			{
				UserId = adminUser.Id,
				RoleId = systemAdminRole.Id,
				TenantId = null
			};

			context.UserRoles.Add(userRole);
			context.SaveChanges();

			Console.WriteLine("✅ System Admin seeded: systemadmin@test.com / Admin@123");
		}
	}
}
