using System.Linq.Expressions;
using DocShare.Application.Abstractions;
using DocShare.Application.Pagination;
using DocShare.Application.Specifications.Interface;
using DocShare.Core.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocShare.Infrastructure.Persistence.Repositories;

public class GenericRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class, IEntity
{
    protected readonly AppDbContext _context;

    public GenericRepository(AppDbContext context)
    {
        _context = context;
    }

    #region "Specification"
    public virtual Task<TEntity?> GetBySpec(ISpecification<TEntity> specification, CancellationToken cancellationToken = default)
        => ApplySpecification(specification).FirstOrDefaultAsync(cancellationToken);

    public virtual Task<TResult?> GetBySpec<TResult>(
        ISpecification<TEntity> specification, Expression<Func<TEntity, TResult>> selector, CancellationToken cancellationToken = default)
        => ApplySpecification(specification).Select(selector).FirstOrDefaultAsync(cancellationToken);

    public virtual async Task<PaginatedResponse<TResult>> GetPaginatedListBySpec<TResult>(
        ISpecification<TEntity> specification,
        PaginationRequest request,
        Expression<Func<TEntity, TResult>> selector,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, PaginationRequest.MaxPageSize);
        var pageNumber = Math.Clamp(request.PageNumber, 1, int.MaxValue / pageSize);
        var query = ApplySpecification(specification);
        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(selector)
            .ToListAsync(cancellationToken);
        return new PaginatedResponse<TResult>(items, totalItems, pageNumber, pageSize);
    }

    protected IQueryable<TEntity> ApplySpecification(ISpecification<TEntity> specification)
        => specification.BuildQuery(_context.Set<TEntity>());
    #endregion

    #region "Save"
    public virtual async Task<TEntity> Add(TEntity entity, CancellationToken cancellationToken = default)
    {
        _context.Set<TEntity>().Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public virtual Task Save(CancellationToken cancellationToken = default) => _context.SaveChangesAsync(cancellationToken);

    /// <summary>Adds the row; false, saving nothing, when the named unique index refuses it.</summary>
    protected async Task<bool> TryAddUniqueAsync<T>(T entity, string uniqueIndex, CancellationToken cancellationToken) where T : class, IEntity
    {
        var entry = _context.Set<T>().Add(entity);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } violation
            && violation.ConstraintName == uniqueIndex)
        {
            entry.State = EntityState.Detached;
            return false;
        }
    }
    #endregion
}
