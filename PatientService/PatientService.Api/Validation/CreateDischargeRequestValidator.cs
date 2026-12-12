using FluentValidation;
using PatientService.Application.Discharges;
namespace PatientService.Api.Validation;
public sealed class CreateDischargeRequestValidator : AbstractValidator<CreateDischargeRequest>
{
    public CreateDischargeRequestValidator()
    {
        RuleFor(x => x.AdmissionId).NotEmpty();

        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
