using DocShare.Application.Specifications.Interface;
using DocShare.Core.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace DocShare.Application.Specifications;

public abstract class BaseSpecification<T> : ISpecification<T> where T : class, IEntity
{
    public bool AsNoTracking { get; set; } = true;

    public virtual IQueryable<T> BuildQuery(IQueryable<T> query)
    {
        query = ApplyBaseFilters(query);
        query = ApplyIncludes(query);
        query = ApplyFilters(query);
        query = ApplySearch(query);
        query = ApplySorting(query);
        return query;
    }

    public virtual IQueryable<T> ApplyBaseFilters(IQueryable<T> query) => AsNoTracking ? query.AsNoTracking() : query;

    public virtual IQueryable<T> ApplyIncludes(IQueryable<T> query) => query;

    public virtual IQueryable<T> ApplyFilters(IQueryable<T> query) => query;

    public virtual IQueryable<T> ApplySearch(IQueryable<T> query) => query;

    public virtual IQueryable<T> ApplySorting(IQueryable<T> query) => query;

    /// <summary>What to look for, in lower case; empty when there is nothing. PostgreSQL refuses a NUL character.</summary>
    protected static string SearchText(string? term) => (term ?? string.Empty).Replace("\0", string.Empty).Trim().ToLowerInvariant();
}
