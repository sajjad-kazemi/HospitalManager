using FluentValidation;
using PatientService.Application.Admissions;

namespace PatientService.Api.Validation;

public sealed class CreateAdmissionRequestValidator : AbstractValidator<CreateAdmissionRequest>
{
    public CreateAdmissionRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.RoomNumber).MaximumLength(20);
        RuleFor(x => x.BedNumber).MaximumLength(20);
    }
}
