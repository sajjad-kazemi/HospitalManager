# API handoff

Base: https://localhost:7201/api. Send Authorization: Bearer <accessToken>.
POST /auth/login accepts email/password and returns accessToken/expiresAt.
GET /auth/me returns identity and roles. Admin can perform every operation below.

## Routes and other allowed roles

| Resource | Routes | Roles besides Admin |
|---|---|---|
| Employees | GET/POST /employees; GET/PUT/DELETE /employees/{id}; POST /employees/{id}/roles; POST /employees/{id}/restore | None |
| Navigation | GET /menu | Authenticated employees |
| Menu settings | GET/POST /admin/menu-items; GET /admin/menu-items/destinations; PUT /admin/menu-items/{id} | None |
| Patients | POST /patients; PUT /patients/{id} (same demographic fields) | Receptionist |
| Patients | POST /patients/search; GET /patients/{id} | Receptionist, Doctor, Nurse |
| Departments | GET /departments | Authenticated employees |
| Admissions | POST /admissions; POST /admissions/{id}/assign-department | Receptionist |
| Admissions | POST /admissions/search; GET /admissions/{id}; GET /admissions/{id}/history | Receptionist, Doctor, Nurse |
| Medical records | POST/GET /admissions/{id}/medical-records; GET /admissions/{id}/medical-records/{recordId} | Doctor |
| Transfers | POST /transfers; POST /transfers/{id}/complete | Nurse |
| Transfers | POST /transfers/{id}/approve or /reject | Doctor |
| Transfers | GET /transfers/{id}; GET /transfers/{id}/history; POST /transfers/search | Doctor, Nurse |
| Discharges | POST /discharges | Nurse |
| Discharges | POST /discharges/{id}/approve or /reject | Doctor |
| Discharges | POST /discharges/{id}/complete | Receptionist |
| Discharges | GET /discharges/{id}; GET /discharges/{id}/history; POST /discharges/search | Receptionist, Doctor, Nurse |

Use these permissions for UI controls; backend authorization is authoritative.
Medical-record reads remain Doctor/Admin only.

## Workflow payloads

Register: POST /patients

    { "firstName": "Sara", "lastName": "Ahmadi", "nationalCode": "1234567890", "birthDate": "1995-05-12", "gender": 2 }

Create Draft: POST /admissions

    { "patientId": "<patientId>", "roomNumber": "101", "bedNumber": "1" }

Add record: POST /admissions/{id}/medical-records

    { "reason": "Observation required", "notes": "Initial examination completed" }

Activate: POST /admissions/{id}/assign-department

    { "departmentId": "<id from GET /departments>" }

Request transfer: POST /transfers

    { "admissionId": "<admissionId>", "toDepartmentId": "<another departmentId>", "reason": "Requires monitoring" }

Request discharge: POST /discharges

    { "admissionId": "<admissionId>", "reason": "Treatment completed" }

Approve then complete using the returned transfer/discharge ID; action endpoints
have no body. IDs are GUIDs; dates use yyyy-MM-dd and timestamps include offsets.
Author/requester/approver IDs come from JWTs, never the request body.

One Draft/Active admission per patient. Open transfers and discharges block one
another. Only Requested workflows can be rejected. Approved workflows must be
completed; cancellation after approval is not implemented.

## Filtering and pagination

POST /patients/search, /admissions/search, /transfers/search and /discharges/search
share this JSON request. Example: admission history for a particular patient:

    {
      "pageNumber": 1,
      "pageSize": 20,
      "match": "and",
      "filters": [
        { "col": "patientId", "type": "equal", "value": "<patientId>" }
      ]
    }

Add a status=1 filter to display the active admission.

| List | Allowed filter fields |
|---|---|
| Patients | id, firstName, lastName, nationalCode, birthDate, gender, createdAt |
| Admissions | id, patientId, status, admissionDate, createdAt, createdByUserId |
| Transfers | id, admissionId, fromDepartmentId, toDepartmentId, status, reason, requestedAt |
| Discharges | id, admissionId, status, reason, requestedAt |

Operators: equal, notEqual, contains, startsWith, endsWith, greaterThan,
greaterThanOrEqual, lessThan, lessThanOrEqual. Text operators require strings;
ordering requires dates/numbers, not enums or GUIDs. Enum filter values are JSON
numbers. Field/operator/match names ignore case; string comparison uses SQL
collation. Nullable fields, nested property paths and groups are unsupported.

Defaults: page 1, size 20, AND, empty filters. Page size 1–100, maximum 20 filters.
Set match=or for alternatives. Empty filters match all items. Fixed newest-first
sorting with ID tie-breaking. Count and page are separate database queries.

Response:

    { "items": [], "pageNumber": 1, "pageSize": 20, "totalCount": 0, "totalPages": 0 }

Departments and per-admission medical records are small, unpaged lists.
Process history is chronological and scoped by process ID.

## Numeric statuses

- Gender: Unknown 0, Male 1, Female 2, Other 3.
- Admission: Draft 0, Active 1, Discharged 2.
- Transfer/Discharge: Requested 0, Approved 1, Completed 2, Rejected 3.

Activation requires a medical record. Transfer completion changes department.
Discharge completion sets DischargeDate and status 2. Historical records and
the last department are retained.

## HTTP errors

Creation: 201 with object and Location. Reads/actions: 200. No-result pages:
200 with empty items.

- 400: input/filter validation. Display the errors dictionary.
- 401: missing/invalid/expired token. Prompt login.
- 403: role does not permit the operation.
- 404: referenced resource does not exist.
- 409: business state or concurrency conflict. Reload the resource and show a
  safe message. Do not automatically retry state-changing commands.
- 503: Identity is unavailable or timed out. Protected actions require current account and session validation.
- 500/502: unexpected/internal failure. Use traceId for diagnostics.

Global failures use ProblemDetails: status, title, instance, traceId.
Validation includes field keys such as Filters[0].Value. Ordinary controller
401/404 responses may use ASP.NET Core's default format: traceId is not mandatory
on every response. Role changes, deactivation and restoration invalidate previously issued tokens.

## UI screen checklist

Login → patient table → patient admissions → admission details.
Compose admission details from GET admission, medical records (Doctor/Admin)
and admission history. Department lookup supplies dropdowns. Transfer/discharge
screens use search, detail, history and role-controlled action buttons.
Employee and menu administration are Admin-only.

See [administration examples](ADMIN.md) for request bodies and version fields.
