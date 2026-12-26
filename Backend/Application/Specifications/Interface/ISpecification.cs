namespace DocShare.Application.Specifications.Interface;

public interface ISpecification<T>
{
    bool AsNoTracking { get; }

    IQueryable<T> BuildQuery(IQueryable<T> query);
    IQueryable<T> ApplyBaseFilters(IQueryable<T> query);
    IQueryable<T> ApplyIncludes(IQueryable<T> query);
    IQueryable<T> ApplyFilters(IQueryable<T> query);
    IQueryable<T> ApplySearch(IQueryable<T> query);
    IQueryable<T> ApplySorting(IQueryable<T> query);
}
