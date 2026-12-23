# HospitalManager

Educational .NET 10 hospital backend. PatientService is the public REST API;
IdentityService owns employees, passwords, roles and JWT signing through internal
HTTPS/gRPC. Each service owns Api/Application/Domain/Infrastructure projects and
its own SQL Server database.

Implemented: employees, patient registration/search, admission, medical records,
activation, transfer, discharge, history, concurrency, generic filtering/pagination.
No shared entities, cross-database foreign keys, gateway, broker or workflow engine.

## Prerequisites

.NET 10 SDK, Visual Studio ASP.NET Core workload, SQL Server and a trusted
development HTTPS certificate:

    dotnet dev-certs https --trust

Open HospitalManager.slnx. Existing local secrets and databases remain valid.

## Configuration

Right-click each API in Visual Studio → Manage User Secrets.

IdentityService.Api requires:

    {
      "InternalGrpc:ServiceKey": "<same random secret in both APIs>",
      "Jwt:PrivateKey": "<base64 PKCS8 RSA private key>",
      "BootstrapAdmin:Email": "<your admin email>",
      "BootstrapAdmin:Password": "<your admin password>",
      "BootstrapAdmin:FirstName": "Hospital",
      "BootstrapAdmin:LastName": "Administrator"
    }

PatientService.Api requires:

    {
      "InternalGrpc:ServiceKey": "<same random secret in both APIs>",
      "Jwt:PublicKey": "<base64 SubjectPublicKeyInfo RSA public key>"
    }

Do not commit passwords, tokens, private keys or service credentials.
Issuer/audience and the 30-minute lifetime are in appsettings. Development SQL
connections use DESKTOP-C1DDDOS, databases identity and hospital-manager, Windows
authentication, encryption and trusted local SQL certificates. Override
ConnectionStrings:IdentityDb or ConnectionStrings:PatientDb in the respective
API's secrets when using another server. Patient's IdentityGrpc:Address defaults
to https://localhost:7101.

For a new installation only, generate keys in PowerShell 7 (not Windows
PowerShell 5), from the repository root:

    $rsa = [System.Security.Cryptography.RSA]::Create(2048)
    $identityPath = ".\IdentityService\IdentityService.Api\IdentityService.Api.csproj"
    $patientPath = ".\PatientService\PatientService.Api\PatientService.Api.csproj"
    $private = [Convert]::ToBase64String($rsa.ExportPkcs8PrivateKey())
    $public = [Convert]::ToBase64String($rsa.ExportSubjectPublicKeyInfo())
    dotnet user-secrets set "Jwt:PrivateKey" $private --project $identityPath
    dotnet user-secrets set "Jwt:PublicKey" $public --project $patientPath
    $rsa.Dispose()
    $private = $null
    $public = $null

Set the remaining secrets in Visual Studio. Existing installations should keep
their keys. Use a sufficiently long random service credential. Password rules:
eight characters minimum, one uppercase character and one digit; lowercase and
punctuation are optional. Startup seeds Admin/Receptionist/Doctor/Nurse and the
initial Admin if missing; it does not reset an existing Admin's password.
Public registration is disabled.

## Migrations and build

In Visual Studio Package Manager Console (PM>, not a PowerShell terminal):

    Update-Database -Context HospitalIdentityDbContext -Project IdentityService.Infrastructure -StartupProject IdentityService.Api
    Update-Database -Context PatientDbContext -Project PatientService.Infrastructure -StartupProject PatientService.Api

Apply the existing migrations, including AddEmployeeSessions (Identity) and
AddNavigationMenu (Patient). Sign in again after updating both services.
Startup does not apply migrations or drop databases. Preserve existing data.

From the repository root:

    dotnet restore HospitalManager.slnx
    dotnet build HospitalManager.slnx --no-restore

NU1900 means NuGet could not retrieve vulnerability data: check network access to
api.nuget.org, then retry restore. Do not disable auditing to hide it.

## Start and stop

Set IdentityService.Api and PatientService.Api as multiple startup projects in
Visual Studio. Identity uses HTTPS 7101; Patient uses HTTPS 7201.
Only Patient launches a browser. Alternatively use two separate terminals:

    dotnet run --project IdentityService/IdentityService.Api
    dotnet run --project PatientService/PatientService.Api

Open https://localhost:7201/swagger. POST /api/auth/login with your configured
Admin account; paste accessToken into Authorize. The frontend calls only Patient.
Identity signs JWTs. Patient checks the JWT signature and asks Identity to
verify the account and session version for each protected request. Deactivation,
restoration and role changes invalidate earlier tokens. If Identity is
unavailable, protected requests return 503. Sign-out discards the token.

Stop Visual Studio debugging or Ctrl+C in both terminals when finished. Running
services can lock DLLs: stop them before rebuilding.

## Frontend connection

Public base URL: https://localhost:7201/api.
See [API handoff](docs/API.md) for routes, roles, payloads and error handling.

CORS defaults: http://localhost:4200 and http://localhost:5173.
Configure Cors:AllowedOrigins with the exact frontend origin, no trailing slash.
Authorization and Content-Type headers are allowed; Location is exposed.
CORS uses explicit origins, no cookies/AllowCredentials. Identity stays internal.
Swagger is enabled in Development only.

## Repeatable verification

Optional tooling: Python 3 and SQL Server sqlcmd on PATH. After building, stop
both APIs and ensure bootstrap secrets match the existing Admin account:

    python scripts/verify_backend.py

The standard-library runner starts both services, logs in through real gRPC,
checks CORS, performs admission → transfer → discharge, checks invalid actions,
history, concurrent completion and readmission, then checks Identity outages.
It uses local self-signed HTTPS bypass only in its Python client. The .NET gRPC
client still validates the development certificate normally.

It creates temporary patient fixtures, deletes only captured GUIDs and stops
only processes it started in finally blocks. SQL cleanup requires Windows
authentication to hospital-manager; failure is reported. Use a disposable
development database. Credentials and tokens are never printed.

This smoke suite does not replace a comprehensive unit/load-test suite. Manual
role/concurrency checks were also performed during workflow implementation.
Production deployment, refresh tokens, notifications and UI implementation are
outside this backend milestone.


## Audit trail

Apply the AddAuditEntries migration in both services before starting the APIs.
Each database owns its own dbo.AuditEntries table. PatientService records matched
controller requests, including reads, searches, rejected requests and failures.
IdentityService records unary calls reaching the audit interceptor, excluding
successful session probes. Use TraceId to correlate calls, not as proof of identity.
On login the authenticated employee ID is recorded on the Identity side.

Run this read-only query separately in each database with a restricted account.

```sql
SELECT TOP (100) OccurredAt, ActorId, Operation, Result, Targets, TraceId
FROM dbo.AuditEntries
ORDER BY Id DESC;
```

Targets contains selected record identifiers, role names or permission keys.
Treat these as restricted data. The audit writer uses an independent context and
a five-second timeout. A failed write emits a critical log and does not roll back
a business transaction. This is a request history, not a transaction ledger.
