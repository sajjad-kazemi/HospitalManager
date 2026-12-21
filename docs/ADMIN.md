# Employee and menu administration

Apply the two existing EF Core migrations through the commands in [README](../README.md).
The Identity migration keeps existing accounts active. Previously issued access tokens
require a fresh sign-in.

## Employee API

Use an Admin bearer token for every operation. Use
`GET /api/employees?pageNumber=1&pageSize=20&search=example&role=Nurse&status=active`
to page through users. Search and role are optional. Status accepts `active`,
`inactive` and `all`. Responses include `isActive` and an opaque `version`.

`POST /api/employees`

    { "firstName": "Sara", "lastName": "Ahmadi", "email": "sara@example.invalid", "password": "<initial password>", "roles": ["Nurse"] }

`PUT /api/employees/{id}`

    { "firstName": "Sara", "lastName": "Ahmadi", "email": "sara@example.invalid", "roles": ["Doctor"], "version": "<current version>" }

Roles in an update replace the existing set. To deactivate, call
`DELETE /api/employees/{id}?version=<current version>`. The response has the new
version and inactive status. To restore, call `POST /api/employees/{id}/restore`
with `{ "version": "<current version>" }`. Account IDs and history are retained.
Reload after a 409 and review current data before retrying. Self-deactivation,
self-demotion and changes that would leave no active Admin are rejected. The
bootstrap Admin cannot be deactivated, demoted or assigned a different email.

Role changes and deactivation revoke old sessions at the next protected request.
Identity unavailability returns 503 and does not sign the user out.

## Menu API

`GET /api/menu` returns the signed-in employee's available links. Admin can use
`GET /api/admin/menu-items` to read current settings and
`PUT /api/admin/menu-items/patients` to update an item.

    { "title": "فهرست بیماران", "sortOrder": 10, "isVisible": true, "roles": ["Admin", "Nurse"], "version": "<current version>" }

Admin can create an item with `POST /api/admin/menu-items`. Use
`GET /api/admin/menu-items/destinations` to discover available destinations.

    { "destination": "patients", "title": "فهرست پذیرش", "sortOrder": 40, "isVisible": true, "roles": ["Receptionist"] }

Apply the PatientService migration `AddMenuItemDestination` before using creation.
Existing menu items keep their destination, title, order, and roles.

Menu roles determine link visibility within each
destination's existing access policy. Changing menu roles cannot grant access
to a management page. The menu management link stays available to Admin.
