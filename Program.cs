using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using Tazkarti.Api.Data;
using Tazkarti.Api.Models;
using Tazkarti.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("TazkartiDb")
    ?? throw new InvalidOperationException("Connection string 'TazkartiDb' is missing.");

builder.Services.AddDbContext<TazkartiDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtSigningKey) || Encoding.UTF8.GetByteCount(jwtSigningKey) < 32)
{
    throw new InvalidOperationException(
        "Set Jwt:SigningKey to a secret of at least 32 bytes using user-secrets or environment variables.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Tazkarti.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "Tazkarti.Web";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey));

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<TazkartiDbContext>()
    .AddSignInManager();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorizationBuilder()
    // Admins manage the system; they never book seats, even if their account also holds the Client role.
    .AddPolicy("Client", policy => policy
        .RequireRole(RoleNames.Client)
        .RequireAssertion(context => !context.User.IsInRole(RoleNames.Admin)))
    .AddPolicy("Admin", policy => policy.RequireRole(RoleNames.Admin));

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IAdminService, AdminService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseDefaultFiles();
app.UseStaticFiles();

using (var scope = app.Services.CreateScope())
{
    // Hosted environments (e.g. Azure) set Database:MigrateOnStartup=true so the schema is created/updated on boot.
    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        await scope.ServiceProvider.GetRequiredService<TazkartiDbContext>().Database.MigrateAsync();
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<TazkartiDbContext>();
    foreach (var roleName in new[] { RoleNames.Client, RoleNames.Admin })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not initialize the {roleName} role: {string.Join(", ", result.Errors.Select(error => error.Code))}");
            }
        }
    }

    var adminEmail = builder.Configuration["AdminBootstrap:Email"];
    var adminPassword = builder.Configuration["AdminBootstrap:Password"];
    if (!string.IsNullOrWhiteSpace(adminEmail) || !string.IsNullOrWhiteSpace(adminPassword))
    {
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "Configure both AdminBootstrap:Email and AdminBootstrap:Password to provision the initial Admin account.");
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var adminUser = await userManager.FindByEmailAsync(adminEmail.Trim());
        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = adminEmail.Trim(),
                Email = adminEmail.Trim(),
                DisplayName = "Tazkarti Administrator",
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not provision the Admin account: {string.Join(", ", createResult.Errors.Select(error => error.Code))}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, RoleNames.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(adminUser, RoleNames.Admin);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign the Admin role: {string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
            }
        }

        // An Admin account must not also be a Client (e.g. if the email was first registered publicly).
        if (await userManager.IsInRoleAsync(adminUser, RoleNames.Client))
        {
            var removeResult = await userManager.RemoveFromRoleAsync(adminUser, RoleNames.Client);
            if (!removeResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not remove the Client role from the Admin account: {string.Join(", ", removeResult.Errors.Select(error => error.Code))}");
            }
        }
    }

    // Sample events: always in Development; in a hosted demo when SampleData:Seed=true.
    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("SampleData:Seed"))
    {
        await DevelopmentSeeder.SeedAsync(dbContext);
    }
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("index.html");

app.Run();
