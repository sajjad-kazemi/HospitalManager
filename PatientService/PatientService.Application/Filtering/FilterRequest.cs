using System.Text.Json;

namespace PatientService.Application.Filtering;

/// <summary>A public field name, comparison operator, and JSON scalar value.</summary>
public sealed record FilterRequest
{
    public string Col { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public JsonElement Value { get; init; }
}
