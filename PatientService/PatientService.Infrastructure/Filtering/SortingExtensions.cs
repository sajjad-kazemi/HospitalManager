using System.Linq.Expressions;
using PatientService.Application.Errors;
using PatientService.Application.Filtering;

namespace PatientService.Infrastructure.Filtering;

public static class SortingExtensions
{
    public static IOrderedQueryable<T> ApplySorting<T>(this IQueryable<T> source,
        ListRequest request, FilterFieldMap<T> fields, string defaultKey, params string[] allowed)
    {
        static InvalidFilterException Invalid() => new(new Dictionary<string, string[]>
            { ["Sort"] = ["Invalid sort column or direction."] });
        if (request.Sort is null || request.Sort.Count > 8) throw Invalid();
        var query = source.ApplyFilters(request.ColumnFilters, "and", fields);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<SortRequest> sort = request.Sort.Count == 0 ? [new(defaultKey, "desc")] : request.Sort;
        foreach (var item in sort)
        {
            if (item is null || string.IsNullOrEmpty(item.Col) || !seen.Add(item.Col)
                || item.Direction is not ("asc" or "desc")
                || !allowed.Contains(item.Col, StringComparer.OrdinalIgnoreCase)
                || !fields.TryGet(item.Col, out var selector)) throw Invalid();
            var method = (seen.Count == 1 ? "OrderBy" : "ThenBy") + (item.Direction == "desc" ? "Descending" : "");
            var call = Expression.Call(typeof(Queryable), method, [typeof(T), selector!.ReturnType],
                query.Expression, Expression.Quote(selector));
            query = query.Provider.CreateQuery<T>(call);
        }
        return (IOrderedQueryable<T>)query;
    }
}
