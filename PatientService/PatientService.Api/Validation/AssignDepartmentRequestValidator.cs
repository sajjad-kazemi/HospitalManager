using FluentValidation;
using PatientService.Application.Admissions;

namespace PatientService.Api.Validation;

public sealed class AssignDepartmentRequestValidator : AbstractValidator<AssignDepartmentRequest>
{
    public AssignDepartmentRequestValidator() => RuleFor(request => request.DepartmentId).NotEmpty();
}
