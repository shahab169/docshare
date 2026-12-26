using System.Linq.Expressions;
using DocShare.Application.Pagination;
using DocShare.Application.Specifications.Interface;
using DocShare.Core.Domain.Common;

namespace DocShare.Application.Abstractions;

public interface IGenericRepository<TEntity> where TEntity : class, IEntity
{
    #region "Specification"
    Task<TEntity?> GetBySpec(ISpecification<TEntity> specification, CancellationToken cancellationToken = default);
    Task<TResult?> GetBySpec<TResult>(ISpecification<TEntity> specification, Expression<Func<TEntity, TResult>> selector, CancellationToken cancellationToken = default);
    Task<PaginatedResponse<TResult>> GetPaginatedListBySpec<TResult>(ISpecification<TEntity> specification, PaginationRequest request, Expression<Func<TEntity, TResult>> selector, CancellationToken cancellationToken = default);
    #endregion

    #region "Save"
    Task<TEntity> Add(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Saves the changes made to tracked entities.</summary>
    Task Save(CancellationToken cancellationToken = default);
    #endregion
}
