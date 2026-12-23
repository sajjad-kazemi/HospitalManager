using IdentityService.Api.Grpc;
using IdentityService.Api.Validation;
using FluentValidation;
using HospitalManager.Contracts.Identity.V1;
using IdentityService.Application.Authentication;
using IdentityService.Infrastructure;
using IdentityService.Infrastructure.Authentication;
using IdentityService.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Audience))
    .Validate(options => options.AccessTokenMinutes > 0)
    .Validate(options => !string.IsNullOrWhiteSpace(options.PrivateKey))
    .ValidateOnStart();

builder.Services.AddSingleton<
    IAccessTokenGenerator,
    JwtAccessTokenGenerator>();

builder.Services.AddSingleton<HospitalManager.Auditing.AuditWriter<HospitalIdentityDbContext>>();
builder.Services.AddControllers();
builder.Services.AddScoped<IValidator<CreateEmployeeRequest>, CreateEmployeeRequestValidator>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<HospitalIdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("IdentityDb")
        ?? throw new InvalidOperationException(
            "IdentityDb connection string is missing.")));

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<HospitalIdentityDbContext>();

builder.Services.AddScoped<IdentityDataSeeder>();
builder.Services.AddScoped<PermissionDirectory>();
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<AuditInterceptor>();
    options.Interceptors.Add<ServiceKeyInterceptor>();
});

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Missing Jwt:Issuer");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Missing Jwt:Audience");

var privateKey = builder.Configuration["Jwt:PrivateKey"]
    ?? throw new InvalidOperationException("Missing Jwt:PrivateKey");

var verificationRsa = RSA.Create();
verificationRsa.ImportPkcs8PrivateKey(
    Convert.FromBase64String(privateKey),
    out _);

builder.Services.AddSingleton<RSA>(verificationRsa);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is not null)
                    return;
                var principal = context.Principal;
                if (!Guid.TryParse(principal?.FindFirst("sub")?.Value, out var id) ||
                    !Guid.TryParse(principal?.FindFirst("session_version")?.Value, out var version))
                {
                    context.Fail("A current session is required.");
                    return;
                }
                var db = context.HttpContext.RequestServices.GetRequiredService<HospitalIdentityDbContext>();
                if (!await db.Users.AnyAsync(user => user.Id == id && user.IsActive && user.SessionVersion == version,
                    context.HttpContext.RequestAborted))
                {
                    context.Fail("The session is no longer valid.");
                    return;
                }
                var permissions = context.HttpContext.RequestServices.GetRequiredService<PermissionDirectory>();
                var keys = await permissions.EffectiveAsync(id, context.HttpContext.RequestAborted);
                var identity = (System.Security.Claims.ClaimsIdentity)principal!.Identity!;
                foreach (var key in keys)
                    identity.AddClaim(new System.Security.Claims.Claim(Permissions.Claim, key));
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new RsaSecurityKey(verificationRsa),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var key in Permissions.All)
        options.AddPolicy(key, policy => policy.RequireAuthenticatedUser().RequireClaim(Permissions.Claim, key));
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider
        .GetRequiredService<IdentityDataSeeder>();

    await seeder.SeedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGrpcService<IdentityInternalGrpcService>();

//app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));

app.Run();
