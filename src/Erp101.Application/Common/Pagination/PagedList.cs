namespace Erp101.Application.Common.Pagination;

/// <summary>Standard paged response: <c>{ items, page, pageSize, total }</c>.</summary>
public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total)
{
    public bool HasNextPage => Page * PageSize < Total;
}

/// <summary>Paging input shared by list queries. Page is 1-based, page size is capped.</summary>
public sealed record PageRequest(int Page = 1, int PageSize = 50)
{
    public const int MaxPageSize = 200;

    /// <summary>Far beyond any real list, and small enough that <see cref="Skip"/> cannot overflow.</summary>
    public const int MaxPage = 1_000_000;

    public int Skip => (Math.Clamp(Page, 1, MaxPage) - 1) * Take;

    public int Take => Math.Clamp(PageSize, 1, MaxPageSize);
}
