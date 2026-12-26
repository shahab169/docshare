namespace DocShare.Application.Pagination;

public class PaginationRequest
{
    public const int MaxPageSize = 100;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SearchTerm { get; set; }
    public string SortMode { get; set; } = "desc";
    public string SortBy { get; set; } = "";
}
