namespace ProjectService.Core.Abstractions;

public class PagingOptions
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    
    public int Skip => (Page - 1) * PageSize;
    public int Take => PageSize;
}

public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = new List<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

