using PatientService.Domain.Enums;

namespace PatientService.Application.Admissions;

public sealed record AdmissionDetails(
    Guid Id,
    Guid PatientId,
    Guid? DepartmentId,
    DateTimeOffset AdmissionDate,
    DateTimeOffset? DischargeDate,
    string? RoomNumber,
    string? BedNumber,
    AdmissionStatus Status,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt);
