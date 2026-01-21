using Microsoft.EntityFrameworkCore;
using FluentValidation;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Infrastructure.Repositories;
using TenantCoreApi.Infrastructure.Services;
using TenantCoreApi.Infrastructure.Services.Kratos;
using TenantCoreApi.Infrastructure.Services.Keto;
using TenantCoreApi.Infrastructure.Services.Hydra;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Validators;
using TenantCoreApi.Api.Middleware;
using Microsoft.Extensions.Caching.Memory;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers(options =>
{
    // Add global action filter to ensure correlation IDs in error responses
    options.Filters.Add<TenantCoreApi.Api.Filters.CorrelationIdActionFilter>();
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Tenant Core API",
        Version = "v1",
        Description = "Multi-tenant IAM & Tenant Management API"
    });
});

// Add HTTP Context Accessor
builder.Services.AddHttpContextAccessor();

// Configure CORS
// SECURITY: In production, CORS origins should be configured via environment variables
// Default allows localhost for development only
var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]?.Split(',', StringSplitOptions.RemoveEmptyEntries)
    .Select(o => o.Trim())
    .ToArray()
    ?? (builder.Environment.IsDevelopment() 
        ? new[] { "http://localhost:3000", "http://localhost:5173" }
        : Array.Empty<string>());

Console.WriteLine("Allowed origins: " + string.Join(", ", allowedOrigins));
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "CORS allowed origins must be configured in production. " +
        "Set the 'Cors:AllowedOrigins' configuration value or CORS__ALLOWEDORIGINS environment variable.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetPreflightMaxAge(TimeSpan.FromSeconds(86400)); // Cache preflight for 24 hours
    });
});

// Add FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<OnboardTenantRequestValidator>();

// Add action filters (also registered globally in AddControllers above)
builder.Services.AddScoped<TenantCoreApi.Api.Filters.CorrelationIdActionFilter>();

// Database Configuration
// Connection string must be provided via environment variables
// Required environment variables: DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD
// In production, these must be set - no default values are allowed
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Validate that all required connection string components are present
if (string.IsNullOrWhiteSpace(connectionString) || 
    connectionString.Contains("${DB_HOST}") || 
    connectionString.Contains("${DB_PASSWORD}"))
{
    throw new InvalidOperationException(
        "Database connection string is not properly configured. " +
        "Please set the following environment variables: DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD. " +
        "In production, these are required and must not have default values.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Register TenantContext
builder.Services.AddScoped<ITenantContext, TenantContextService>();

// Register Transaction Manager
builder.Services.AddScoped<ITransactionManager, TransactionManager>();

// Register Repositories
builder.Services.AddScoped<ITenantRepository, TenantRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITeamRepository, TeamRepository>();
builder.Services.AddScoped<ITeamMemberRepository, TeamMemberRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();
builder.Services.AddScoped<IRoleAssignmentRepository, RoleAssignmentRepository>();

// Register ORY Service HTTP Clients
builder.Services.AddHttpClient<IKratosService, KratosService>(client =>
{
    var kratosUrl = builder.Configuration["Ory:Kratos:AdminUrl"] ?? "http://kratos:4434";
    client.BaseAddress = new Uri(kratosUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("KetoRead", client =>
{
    var ketoReadUrl = builder.Configuration["Ory:Keto:ReadUrl"] ?? "http://keto:4466";
    client.BaseAddress = new Uri(ketoReadUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("KetoWrite", client =>
{
    var ketoWriteUrl = builder.Configuration["Ory:Keto:WriteUrl"] ?? "http://keto:4467";
    client.BaseAddress = new Uri(ketoWriteUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<IKetoService, KetoService>();

builder.Services.AddHttpClient<IHydraService, HydraService>(client =>
{
    var hydraUrl = builder.Configuration["Ory:Hydra:AdminUrl"] ?? "http://hydra:4445";
    client.BaseAddress = new Uri(hydraUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Register JWKS Service for JWT signature validation
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("JwksService", client =>
{
    var kratosUrl = builder.Configuration["Ory:Kratos:AdminUrl"] ?? "http://localhost:4434";
    client.BaseAddress = new Uri(kratosUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton<IJwksService>(sp =>
{
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient("JwksService");
    var cache = sp.GetRequiredService<IMemoryCache>();
    var logger = sp.GetRequiredService<ILogger<JwksService>>();
    return new JwksService(httpClient, cache, logger);
});

// Register Use Cases
builder.Services.AddScoped<IOnboardTenantUseCase, OnboardTenantUseCase>();
builder.Services.AddScoped<IValidateTenantDomainUseCase, ValidateTenantDomainUseCase>();
builder.Services.AddScoped<ICreateUserUseCase, CreateUserUseCase>();
builder.Services.AddScoped<IGetUserUseCase, GetUserUseCase>();
builder.Services.AddScoped<IListUsersUseCase, ListUsersUseCase>();
builder.Services.AddScoped<IUpdateUserUseCase, UpdateUserUseCase>();
builder.Services.AddScoped<IDeleteUserUseCase, DeleteUserUseCase>();
builder.Services.AddScoped<ICreateTeamUseCase, CreateTeamUseCase>();
builder.Services.AddScoped<IListTeamsUseCase, ListTeamsUseCase>();
builder.Services.AddScoped<IAddTeamMemberUseCase, AddTeamMemberUseCase>();
builder.Services.AddScoped<IRemoveTeamMemberUseCase, RemoveTeamMemberUseCase>();
builder.Services.AddScoped<ICreateRoleUseCase, CreateRoleUseCase>();
builder.Services.AddScoped<IListRolesUseCase, ListRolesUseCase>();
builder.Services.AddScoped<IAssignRoleUseCase, AssignRoleUseCase>();
builder.Services.AddScoped<ICreatePermissionUseCase, CreatePermissionUseCase>();
builder.Services.AddScoped<IListPermissionsUseCase, ListPermissionsUseCase>();
builder.Services.AddScoped<IGetAuthenticationMethodsUseCase, GetAuthenticationMethodsUseCase>();
builder.Services.AddScoped<IRemoveAuthenticationMethodUseCase, RemoveAuthenticationMethodUseCase>();

var app = builder.Build();

// Enable CORS FIRST - must be the absolute first middleware
// CORS needs to handle OPTIONS preflight requests before ANY other middleware processes them
// Use named policy explicitly to ensure it's applied
app.UseCors("DefaultPolicy");

// Configure request size limits to prevent DoS attacks
// Set maximum request body size to 10MB (adjust based on requirements)
app.Use(async (context, next) =>
{
    var maxRequestBodySizeFeature = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
    if (maxRequestBodySizeFeature != null && !maxRequestBodySizeFeature.IsReadOnly)
    {
        maxRequestBodySizeFeature.MaxRequestBodySize = 10 * 1024 * 1024; // 10MB
    }
    await next();
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Add middleware in order
// CorrelationIdMiddleware must be early so correlation IDs are available for error handling
app.UseMiddleware<CorrelationIdMiddleware>();

// RateLimitingMiddleware to prevent API abuse and DDoS attacks
app.UseMiddleware<RateLimitingMiddleware>();

// ExceptionHandlingMiddleware to catch all exceptions with correlation IDs
app.UseMiddleware<ExceptionHandlingMiddleware>();

// JwtValidationMiddleware to validate tokens
app.UseMiddleware<JwtValidationMiddleware>();

// Add Content Security Policy (CSP) headers to prevent XSS attacks
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'; script-src 'none'; style-src 'self' 'unsafe-inline';");
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    
    // Add HSTS (HTTP Strict Transport Security) header in production
    // Forces browsers to use HTTPS for all future requests
    if (!app.Environment.IsDevelopment())
    {
        context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains; preload");
    }
    
    await next();
});

// Configure HTTPS redirection - but skip in development to avoid CORS issues
// In development, allow HTTP connections from localhost
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseAuthorization();
app.MapControllers();

// Ensure database is created (for development only)
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }
}

app.Run();
