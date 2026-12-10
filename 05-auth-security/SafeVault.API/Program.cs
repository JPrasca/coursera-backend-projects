using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SafeVault.API.Data;
using SafeVault.API.Middleware;
using SafeVault.API.Models;
using SafeVault.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SafeVault API",
        Version = "v1",
        Description = "API segura con validación de entrada, consultas SQLite parametrizadas, hashing BCrypt, JWT y RBAC."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Introduce tu token JWT: Bearer {token}"
    });
});

builder.Services.AddSingleton<IInputSanitizer, InputSanitizer>();
builder.Services.AddSingleton<IPasswordService, PasswordService>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ISafeVaultRepository, SafeVaultRepository>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey))
        {
            throw new InvalidOperationException(
                "La configuración 'Jwt:Key' es obligatoria. Defínela con 'dotnet user-secrets' o con la variable de entorno Jwt__Key.");
        }
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "SafeVault.API";
        var jwtAudience = configuration["Jwt:Audience"] ?? "SafeVault.Clients";

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var repository = scope.ServiceProvider.GetRequiredService<ISafeVaultRepository>();
    await repository.InitializeDatabaseAsync();

    var seedEnabled = app.Configuration.GetValue<bool>("SeedAdmin:Enabled");
    if (seedEnabled)
    {
        var adminUsername = app.Configuration["SeedAdmin:Username"] ?? "safevault_admin";
        var adminEmail = app.Configuration["SeedAdmin:Email"] ?? "admin@safevault.local";
        var adminPassword = app.Configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "SeedAdmin está habilitado pero 'SeedAdmin:Password' no está configurada. Defínela con 'dotnet user-secrets' o con la variable de entorno SeedAdmin__Password.");
        }

        if (await repository.GetUserByUsernameAsync(adminUsername) is null)
        {
            var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            await repository.CreateUserAsync(
                adminUsername,
                adminEmail,
                passwordService.HashPassword(adminPassword),
                Roles.Admin);
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
