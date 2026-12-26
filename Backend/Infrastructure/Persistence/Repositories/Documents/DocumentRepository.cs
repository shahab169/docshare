using DocShare.Application.Abstractions;
using DocShare.Application.Exceptions;
using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocShare.Infrastructure.Persistence.Repositories;

public sealed class DocumentRepository : GenericRepository<Document>, IDocumentRepository
{
    public DocumentRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task Save(CancellationToken cancellationToken = default)
    {
        try
        {
            await base.Save(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(ConflictException.OutdatedMessage);
        }
    }

    public Task<bool> TryAddShareAsync(DocumentShare share, CancellationToken cancellationToken = default)
        => TryAddUniqueAsync(share, AppDbContext.DocumentShareIndex, cancellationToken);

    public async Task<bool> SetSharePermissionAsync(
        Guid documentId, Guid userId, SharePermission permission, CancellationToken cancellationToken = default)
        => await _context.DocumentShares
            .Where(share => share.DocumentId == documentId && share.UserId == userId)
            .ExecuteUpdateAsync(share => share.SetProperty(row => row.Permission, permission), cancellationToken) > 0;

    public async Task<bool> RemoveShareAsync(Guid documentId, Guid userId, CancellationToken cancellationToken = default)
        => await _context.DocumentShares
            .Where(share => share.DocumentId == documentId && share.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
