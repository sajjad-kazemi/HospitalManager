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

    // Use the same Persian department labels as the clinical tables in SQL comparisons.
    public FilterFieldMap<TEntity> DepartmentLabel(
        Expression<Func<TEntity, PatientService.Domain.Entities.Department?>> first,
        Expression<Func<TEntity, PatientService.Domain.Entities.Department?>>? second = null)
    {
        Expression<Func<PatientService.Domain.Entities.Department?, string>> label = d =>
            d == null ? "" : d.Code == "EMERGENCY" ? "اورژانس" : d.Code == "ICU" ? "مراقبت‌های ویژه" :
            d.Code == "CARDIOLOGY" ? "قلب" : d.Code == "GENERAL" ? "عمومی" : d.Name;
        var parameter = first.Parameters[0];
        var left = Expression.Invoke(label, first.Body);
        if (second is null)
            return Add("departmentName", Expression.Lambda<Func<TEntity, string>>(left, parameter));
        var right = Expression.Invoke(label, Expression.Invoke(second, parameter));
        var route = Expression.Call(typeof(string).GetMethod(nameof(string.Concat), [typeof(string), typeof(string), typeof(string)])!,
            left, Expression.Constant(" / "), right);
        return Add("departmentName", Expression.Lambda<Func<TEntity, string>>(route, parameter));
    }

    internal bool TryGet(string name, out LambdaExpression? selector) =>
        fields.TryGetValue(name, out selector);
}
