namespace HospitalManager.Contracts.Identity.V1;

public static class Permissions
{
    public const string Claim = "hospital_permission";
    public static readonly string[] All =
    [
        "patients.read",
        "patients.create",
        "patients.edit",
        "admissions.read",
        "admissions.create",
        "admissions.assign",
        "records.read",
        "records.create",
        "transfers.read",
        "transfers.request",
        "transfers.approve",
        "transfers.reject",
        "transfers.complete",
        "discharges.read",
        "discharges.request",
        "discharges.approve",
        "discharges.reject",
        "discharges.complete",
        "departments.read",
        "employees.read",
        "employees.create",
        "employees.edit",
        "employees.deactivate",
        "employees.restore",
        "employees.assignRoles",
        "menu.manage",
    ];
}
