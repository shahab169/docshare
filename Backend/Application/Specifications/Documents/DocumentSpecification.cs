using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocShare.Application.Specifications;

public sealed class DocumentSpecification : BaseSpecification<Document>
{
    public Guid? Id { get; set; }
    public Guid? OwnerId { get; set; }

    /// <summary>Documents someone else owns and shared with this user.</summary>
    public Guid? SharedWithUserId { get; set; }

    public string? SearchTerm { get; set; }

    /// <summary>title or createdAt. Anything else sorts by the last change.</summary>
    public string SortBy { get; set; } = "";
    public bool SortDescending { get; set; } = true;

    /// <summary>Loads the owner and the shares, which the access rules need.</summary>
    public bool IncludePeople { get; set; }

    public override IQueryable<Document> ApplyIncludes(IQueryable<Document> query)
        => IncludePeople
            ? query.Include(document => document.Owner).Include(document => document.Shares).ThenInclude(share => share.User)
            : query;

    public override IQueryable<Document> ApplyFilters(IQueryable<Document> query)
    {
        if (Id != null)
            query = query.Where(document => document.Id == Id);
        if (OwnerId != null)
            query = query.Where(document => document.OwnerId == OwnerId);
        if (SharedWithUserId != null)
            query = query.Where(document => document.Shares.Any(share => share.UserId == SharedWithUserId));
        return query;
    }

    public override IQueryable<Document> ApplySearch(IQueryable<Document> query)
    {
        var term = SearchText(SearchTerm);
        return term.Length == 0 ? query : query.Where(document => document.Title.ToLower().Contains(term));
    }

    public override IQueryable<Document> ApplySorting(IQueryable<Document> query)
    {
        var ordered = SortBy.Trim().ToLowerInvariant() switch
        {
            "title" => SortDescending ? query.OrderByDescending(document => document.Title) : query.OrderBy(document => document.Title),
            "createdat" => SortDescending ? query.OrderByDescending(document => document.CreatedAt) : query.OrderBy(document => document.CreatedAt),
            _ => SortDescending
                ? query.OrderByDescending(document => document.UpdatedAt ?? document.CreatedAt)
                : query.OrderBy(document => document.UpdatedAt ?? document.CreatedAt)
        };

        // The id keeps pages stable when two documents tie.
        return ordered.ThenBy(document => document.Id);
    }
}
