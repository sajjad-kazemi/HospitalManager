using FluentValidation;
using PatientService.Application.Employees;

namespace PatientService.Api.Validation;

public sealed class ListEmployeesQueryValidator : AbstractValidator<ListEmployeesQuery>
{
    public ListEmployeesQueryValidator()
    {
        RuleFor(query => query.PageNumber).InclusiveBetween(1, 1_000_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(100);
        RuleFor(query => query.Role).Must(role => role is null || EmployeeRoleValidation.IsKnownRole(role));
        RuleFor(query => query.Status).Must(status => status is "active" or "inactive" or "all");
    }
}

public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.Version).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Roles).NotNull()
            .Must(roles => roles is null || roles.Count <= 4 && roles.Distinct().Count() == roles.Count);
        RuleForEach(request => request.Roles).Must(EmployeeRoleValidation.IsKnownRole);
    }
}

public sealed class RestoreEmployeeRequestValidator : AbstractValidator<RestoreEmployeeRequest>
{
    public RestoreEmployeeRequestValidator() => RuleFor(request => request.Version).NotEmpty().MaximumLength(100);
}
