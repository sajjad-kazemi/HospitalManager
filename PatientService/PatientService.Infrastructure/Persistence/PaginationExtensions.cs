using Microsoft.EntityFrameworkCore;
using PatientService.Application.Pagination;

namespace PatientService.Infrastructure.Persistence;

public static class PaginationExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IOrderedQueryable<T> query, PageRequest page, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page.PageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(page.PageSize, 1);
        var offset = checked((page.PageNumber - 1) * page.PageSize);

        // Await sequentially: both operations use the same scoped DbContext.
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(offset).Take(page.PageSize).ToListAsync(cancellationToken);
        return new(items, page.PageNumber, page.PageSize, totalCount);
    }
}
