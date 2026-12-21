using PatientService.Api.Authentication;
using PatientService.Application.Navigation;
using PatientService.Infrastructure.Navigation;
using PatientService.Application.Discharges;
using PatientService.Infrastructure.Discharges;
using PatientService.Application.Transfers;
using PatientService.Infrastructure.Transfers;
using PatientService.Application.Departments;
using PatientService.Infrastructure.Departments;
using PatientService.Application.MedicalRecords;
using PatientService.Infrastructure.MedicalRecords;
using PatientService.Application.Filtering;
using PatientService.Application.Admissions;
using PatientService.Infrastructure.Admissions;
using HospitalManager.Contracts.Identity.V1;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PatientService.Application.Authentication;
using PatientService.Application.Employees;
using PatientService.Application.Patients;
using PatientService.Application.Persistence;
using PatientService.Infrastructure.Patients;
using PatientService.Infrastructure.Persistence;
using PatientService.Api.Swagger;
using PatientService.Api.Validation;
using PatientService.Api.Controllers;
using PatientService.Api.ErrorHandling;
using PatientService.Infrastructure;
using PatientService.Infrastructure.Authentication;
using PatientService.Infrastructure.Employees;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<MenuDirectory>();
builder.Services.AddScoped<IValidator<UpdateMenuItemRequest>, UpdateMenuItemRequestValidator>();
builder.Services.AddScoped<IValidator<CreateMenuItemRequest>, CreateMenuItemRequestValidator>();
var uiOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    if (uiOrigins.Length > 0)
        policy.WithOrigins(uiOrigins).AllowAnyHeader().AllowAnyMethod()
            .WithExposedHeaders("Location");
}));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddScoped<IValidator<LoginApiRequest>, LoginApiRequestValidator>();
builder.Services.AddScoped<IValidator<PatientService.Application.Employees.CreateEmployeeRequest>, CreateEmployeeRequestValidator>();
builder.Services.AddScoped<IValidator<AssignEmployeeRoleRequest>, AssignEmployeeRoleRequestValidator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<LoginRequestExampleFilter>();
    options.OperationFilter<PatientSearchExampleFilter>();

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the JWT access token."
        });

    options.AddSecurityRequirement(document =>
    new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddDbContext<PatientDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("PatientDb")
        ?? throw new InvalidOperationException(
            "PatientDb connection string is missing.")));

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:Issuer");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:Audience");

var jwtPublicKey = builder.Configuration["Jwt:PublicKey"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:PublicKey");

var rsa = RSA.Create();

rsa.ImportSubjectPublicKeyInfo(
    Convert.FromBase64String(jwtPublicKey),
    out _);

var rsaSecurityKey = new RsaSecurityKey(rsa);


builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.EventsType = typeof(IdentitySessionEvents);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = rsaSecurityKey,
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

builder.Services.AddSingleton<RSA>(_ => rsa);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ReadClinical", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Admin", "Receptionist", "Doctor", "Nurse"));
    options.AddPolicy("ReadDischarges", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Nurse", "Doctor", "Receptionist", "Admin"));
    options.AddPolicy("RequestDischarges", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Nurse", "Admin"));
    options.AddPolicy("ApproveDischarges", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Doctor", "Admin"));
    options.AddPolicy("CompleteDischarges", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Receptionist", "Admin"));
    options.AddPolicy("ReadTransfers", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Nurse", "Doctor", "Admin"));
    options.AddPolicy("OperateTransfers", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Nurse", "Admin"));
    options.AddPolicy("ApproveTransfers", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Doctor", "Admin"));
    options.AddPolicy("ManageMedicalRecords", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Doctor", "Admin"));
    options.AddPolicy("ManageAdmissions", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Receptionist", "Admin"));
    options.AddPolicy("PatientRegistration", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Receptionist", "Admin"));
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin"));
});

var identityGrpcAddress =
    builder.Configuration["IdentityGrpc:Address"]
    ?? throw new InvalidOperationException(
        "Missing configuration: IdentityGrpc:Address");

builder.Services
    .AddGrpcClient<IdentityInternal.IdentityInternalClient>(
        options => options.Address = new Uri(identityGrpcAddress));

builder.Services.AddScoped<
    IIdentityLoginClient,
    GrpcIdentityLoginClient>();

builder.Services.AddScoped<IEmployeeDirectory, GrpcEmployeeDirectory>();
builder.Services.AddScoped<IdentitySessionEvents>();
builder.Services.AddScoped<IValidator<ListEmployeesQuery>, ListEmployeesQueryValidator>();
builder.Services.AddScoped<IValidator<PatientService.Application.Employees.UpdateEmployeeRequest>, UpdateEmployeeRequestValidator>();
builder.Services.AddScoped<IValidator<RestoreEmployeeRequest>, RestoreEmployeeRequestValidator>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAdmissionRepository, AdmissionRepository>();
builder.Services.AddScoped<IAdmissionService, AdmissionService>();
builder.Services.AddScoped<ITransferRepository, TransferRepository>();
builder.Services.AddScoped<ITransferService, TransferService>();
builder.Services.AddScoped<IDischargeRepository, DischargeRepository>();
builder.Services.AddScoped<IDischargeService, DischargeService>();
builder.Services.AddScoped<IValidator<CreateDischargeRequest>, CreateDischargeRequestValidator>();
builder.Services.AddScoped<IValidator<CreateTransferRequest>, CreateTransferRequestValidator>();
builder.Services.AddScoped<IDepartmentDirectory, DepartmentDirectory>();
builder.Services.AddScoped<IValidator<AssignDepartmentRequest>, AssignDepartmentRequestValidator>();
builder.Services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
builder.Services.AddScoped<IValidator<CreateMedicalRecordRequest>, CreateMedicalRecordRequestValidator>();
builder.Services.AddScoped<IValidator<CreateAdmissionRequest>, CreateAdmissionRequestValidator>();
builder.Services.AddScoped<IPatientRegistrationService, PatientRegistrationService>();
builder.Services.AddScoped<IValidator<RegisterPatientRequest>, RegisterPatientRequestValidator>();
builder.Services.AddScoped<IValidator<ListRequest>, ListRequestValidator>();

var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));

app.MapGet("/health/ready",
    async (PatientDbContext db, CancellationToken cancellationToken) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "Healthy" })
            : Results.StatusCode(503));

app.Run();
