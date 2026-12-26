using System.Text.Json;
using FluentValidation;
using PatientService.Application.Filtering;

namespace PatientService.Api.Validation;

public sealed class ListRequestValidator : AbstractValidator<ListRequest>
{
    private static readonly HashSet<string> Operators = new(StringComparer.OrdinalIgnoreCase)
    {
        "equal", "notEqual", "contains", "startsWith", "endsWith",
        "greaterThan", "greaterThanOrEqual", "lessThan", "lessThanOrEqual"
    };

    public ListRequestValidator()
    {
        RuleFor(x => x.ColumnFilters).NotNull().Must(x => x is { Count: <= 20 });
        RuleForEach(x => x.ColumnFilters).NotNull().Must(f => f is not null && f.Col is { Length: <= 100 }
            && f.Type is not null && Operators.Contains(f.Type) && f.Value.ValueKind switch
            {
                JsonValueKind.String => f.Value.GetString()!.Length <= 200,
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => true,
                _ => false
            });
        RuleFor(x => x.PageNumber).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Match)
            .Must(value => string.Equals(value, "and", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(value, "or", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Match must be 'and' or 'or'.");
        RuleFor(x => x.Filters).NotNull();
        RuleFor(x => x.Filters).Must(filters => filters.Count <= 20)
            .When(x => x.Filters is not null).WithMessage("At most 20 filters are allowed.");
        RuleForEach(x => x.Filters).NotNull();
        RuleForEach(x => x.Filters).ChildRules(filter =>
        {
            filter.RuleFor(x => x.Col).NotEmpty().MaximumLength(100);
            filter.RuleFor(x => x.Type).NotEmpty()
                .Must(value => value is not null && Operators.Contains(value))
                .WithMessage("The filter operator is not supported.");
            filter.RuleFor(x => x.Value).Must(value => value.ValueKind is
                JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
                .WithMessage("Value must be a non-null JSON scalar.");
            filter.RuleFor(x => x.Value)
                .Must(value => value.ValueKind != JsonValueKind.String || value.GetString()!.Length <= 200)
                .WithMessage("String values cannot exceed 200 characters.");
        });
    }
}
