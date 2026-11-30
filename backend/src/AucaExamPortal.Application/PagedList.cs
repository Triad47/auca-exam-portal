using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application;

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;
}

public static class PagedListQueryExtensions
{
    public const int DefaultPageSize = 25;

    public static async Task<PagedList<T>> ToPagedListAsync<T>(
        this IQueryable<T> query, int page, CancellationToken cancellationToken, int pageSize = DefaultPageSize)
    {
        page = Math.Max(1, page);
        var totalCount = await query.CountAsync(cancellationToken);
        var offset = (page - 1L) * pageSize;
        // Check before converting to int so a distant page cannot wrap around to the first page.
        var items = offset >= totalCount ? [] : await query.Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedList<T>(items, page, pageSize, totalCount);
    }
}
