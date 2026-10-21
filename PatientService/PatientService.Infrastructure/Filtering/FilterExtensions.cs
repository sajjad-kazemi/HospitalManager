using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using PatientService.Application.Errors;
using PatientService.Application.Filtering;

namespace PatientService.Infrastructure.Filtering;

public static class FilterExtensions
{
    public static IQueryable<TEntity> ApplyFilters<TEntity>(
        this IQueryable<TEntity> query, IReadOnlyList<FilterRequest> filters,
        string match, FilterFieldMap<TEntity> fields)
    {
        var errors = new Dictionary<string, string[]>();
        if (!string.Equals(match, "and", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(match, "or", StringComparison.OrdinalIgnoreCase))
            errors["Match"] = ["Match must be 'and' or 'or'."];
        if (filters is null)
            throw new InvalidFilterException(new Dictionary<string, string[]>
            {
                ["Filters"] = ["Filters cannot be null."]
            });

        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        Expression? combined = null;
        for (var index = 0; index < filters.Count; index++)
        {
            var filter = filters[index];
            var prefix = $"Filters[{index}]";
            if (filter is null)
            {
                errors[prefix] = ["A filter cannot be null."];
                continue;
            }
            if (string.IsNullOrWhiteSpace(filter.Col) || !fields.TryGet(filter.Col, out var selector))
            {
                errors[prefix + ".Col"] = ["This field cannot be filtered."];
                continue;
            }

            var member = new ParameterReplacer(selector!.Parameters[0], parameter).Visit(selector.Body)!;
            var type = member.Type;
            var operation = filter.Type?.ToLowerInvariant();
            var equality = operation is "equal" or "notequal";
            var text = operation is "contains" or "startswith" or "endswith";
            var ordering = operation is "greaterthan" or "greaterthanorequal" or "lessthan" or "lessthanorequal";

            if ((!equality && !text && !ordering) ||
                (text && type != typeof(string)) ||
                (ordering && !IsOrdered(type)) ||
                (equality && !IsScalar(type)))
            {
                errors[prefix + ".Type"] = ["This operator is not supported for the field."];
                continue;
            }

            if (!TryConvert(filter.Value, type, out var value))
            {
                errors[prefix + ".Value"] = ["Value is not valid for this field."];
                continue;
            }

            // Capture values as closure members so EF can parameterize the SQL.
            var constant = CaptureValue(value!, type);
            Expression predicate = operation switch
            {
                "equal" => Expression.Equal(member, constant),
                "notequal" => Expression.NotEqual(member, constant),
                "greaterthan" => Expression.GreaterThan(member, constant),
                "greaterthanorequal" => Expression.GreaterThanOrEqual(member, constant),
                "lessthan" => Expression.LessThan(member, constant),
                "lessthanorequal" => Expression.LessThanOrEqual(member, constant),
                _ => Expression.AndAlso(
                    Expression.NotEqual(member, Expression.Constant(null, typeof(string))),
                    Expression.Call(member, operation switch
                    {
                        "contains" => nameof(string.Contains),
                        "startswith" => nameof(string.StartsWith),
                        _ => nameof(string.EndsWith)
                    }, Type.EmptyTypes, constant))
            };

            combined = combined is null ? predicate :
                string.Equals(match, "or", StringComparison.OrdinalIgnoreCase)
                    ? Expression.OrElse(combined, predicate)
                    : Expression.AndAlso(combined, predicate);
        }

        if (errors.Count > 0)
            throw new InvalidFilterException(errors);
        return combined is null ? query :
            query.Where(Expression.Lambda<Func<TEntity, bool>>(combined, parameter));
    }

    private static bool IsNumeric(Type type) =>
        type == typeof(byte) || type == typeof(sbyte) ||
        type == typeof(short) || type == typeof(ushort) ||
        type == typeof(int) || type == typeof(uint) ||
        type == typeof(long) || type == typeof(ulong) ||
        type == typeof(float) || type == typeof(double) || type == typeof(decimal);

    private static bool IsOrdered(Type type) =>
        IsNumeric(type) || type == typeof(DateOnly) || type == typeof(DateTimeOffset);

    private static bool IsScalar(Type type) =>
        IsOrdered(type) || type == typeof(string) || type == typeof(Guid) ||
        type == typeof(bool) || type.IsEnum;

    private static bool TryConvert(JsonElement json, Type type, out object? value)
    {
        value = null;
        if (type == typeof(string) && json.ValueKind == JsonValueKind.String)
            value = json.GetString();
        else if (type == typeof(Guid) && json.ValueKind == JsonValueKind.String &&
                 Guid.TryParse(json.GetString(), out var guid))
            value = guid;
        else if (type == typeof(DateOnly) && json.ValueKind == JsonValueKind.String &&
                 DateOnly.TryParseExact(json.GetString(), "yyyy-MM-dd",
                     CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            value = date;
        else if (type == typeof(DateTimeOffset) && json.ValueKind == JsonValueKind.String)
        {
            var input = json.GetString()!;
            var t = input.IndexOf('T');
            var hasOffset = input.EndsWith('Z') ||
                (t >= 0 && (input.IndexOf('+', t) >= 0 || input.IndexOf('-', t) >= 0));
            if (t >= 0 && hasOffset && json.TryGetDateTimeOffset(out var timestamp))
                value = timestamp;
        }
        else if (type == typeof(bool) && json.ValueKind is JsonValueKind.True or JsonValueKind.False)
            value = json.GetBoolean();
        else if ((IsNumeric(type) || type.IsEnum) && json.ValueKind == JsonValueKind.Number)
        {
            try
            {
                var target = type.IsEnum ? Enum.GetUnderlyingType(type) : type;
                var number = JsonSerializer.Deserialize(json.GetRawText(), target);
                if (number is not null)
                {
                    if (type.IsEnum)
                    {
                        if (Enum.IsDefined(type, number))
                            value = Enum.ToObject(type, number);
                    }
                    else if (number is not double d || double.IsFinite(d))
                    {
                        if (number is not float f || float.IsFinite(f))
                            value = number;
                    }
                }
            }
            catch (JsonException) { return false; }
        }
        return value is not null;
    }

    private static Expression CaptureValue(object value, Type type)
    {
        var holderType = typeof(FilterValue<>).MakeGenericType(type);
        var holder = Activator.CreateInstance(holderType, value)!;
        return Expression.Property(Expression.Constant(holder), nameof(FilterValue<int>.Value));
    }

    private sealed class FilterValue<T>(T value)
    {
        public T Value { get; } = value;
    }

    private sealed class ParameterReplacer(ParameterExpression source, ParameterExpression target)
        : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == source ? target : base.VisitParameter(node);
    }
}
