namespace PatientService.Application.Errors;

public sealed class InvalidFilterException(IDictionary<string, string[]> errors)
    : Exception("The search filters are invalid.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}
