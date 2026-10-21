using System.Linq.Expressions;

namespace PatientService.Infrastructure.Filtering;

/// <summary>Explicit public fields; expressions never come from the caller.</summary>
public sealed class FilterFieldMap<TEntity>
{
    private readonly Dictionary<string, LambdaExpression> fields = new(StringComparer.OrdinalIgnoreCase);

    public FilterFieldMap<TEntity> Add<TProperty>(
        string name, Expression<Func<TEntity, TProperty>> selector)
    {
        fields.Add(name, selector);
        return this;
    }

    internal bool TryGet(string name, out LambdaExpression? selector) =>
        fields.TryGetValue(name, out selector);
}
