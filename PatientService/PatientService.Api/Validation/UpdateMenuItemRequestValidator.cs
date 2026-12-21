using FluentValidation;
using PatientService.Application.Navigation;

namespace PatientService.Api.Validation;

public sealed class CreateMenuItemRequestValidator : AbstractValidator<CreateMenuItemRequest>
{
    public CreateMenuItemRequestValidator()
    {
        RuleFor(request => request.Destination).NotEmpty()
            .Must(destination => MenuDirectory.Destinations.Any(target => target.Id == destination));
        RuleFor(request => request.Title).NotEmpty().MaximumLength(100);
        RuleFor(request => request.SortOrder).InclusiveBetween(0, 9999);
        RuleFor(request => request.Roles).NotNull()
            .Must(roles => roles is null || roles.Count <= 4 && roles.Distinct().Count() == roles.Count);
        RuleForEach(request => request.Roles).Must(EmployeeRoleValidation.IsKnownRole);
        RuleFor(request => request.Roles).NotEmpty().When(request => request.IsVisible);
    }
}

public sealed class UpdateMenuItemRequestValidator : AbstractValidator<UpdateMenuItemRequest>
{
    public UpdateMenuItemRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(100);
        RuleFor(request => request.SortOrder).InclusiveBetween(0, 9999);
        RuleFor(request => request.Version).NotEmpty().Matches(@"^[A-Za-z0-9+/]{11}=$");
        RuleFor(request => request.Roles).NotNull()
            .Must(roles => roles is null || roles.Count <= 4 && roles.Distinct().Count() == roles.Count);
        RuleForEach(request => request.Roles).Must(EmployeeRoleValidation.IsKnownRole);
        RuleFor(request => request.Roles).NotEmpty().When(request => request.IsVisible);
    }
}
