using Microsoft.EntityFrameworkCore;
using PatientService.Application.Navigation;
using PatientService.Domain.Entities;

namespace PatientService.Infrastructure.Navigation;

public sealed class MenuRepository(PatientDbContext db) : IMenuRepository
{
    public async Task<IReadOnlyList<MenuItem>> ListAsync(CancellationToken cancellationToken) =>
        await db.Set<MenuItem>().AsNoTracking().Include(item => item.Roles)
            .OrderBy(item => item.SortOrder).ThenBy(item => item.Id).ToListAsync(cancellationToken);

    public Task<MenuItem?> GetForUpdateAsync(string id, CancellationToken cancellationToken) =>
        db.Set<MenuItem>().Include(item => item.Roles)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public void Add(MenuItem item) => db.Set<MenuItem>().Add(item);

    // Advance the row version even when the update only changes role relationships.
    public void TrackVersionCheckedUpdate(MenuItem item) =>
        db.Entry(item).Property(row => row.Title).IsModified = true;
}
