namespace PatientService.Application.Admissions;

public sealed record CreateAdmissionRequest(Guid PatientId, string? RoomNumber, string? BedNumber);
