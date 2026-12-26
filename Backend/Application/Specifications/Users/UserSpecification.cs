using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Specifications;

public sealed class UserSpecification : BaseSpecification<User>
{
    public Guid? Id { get; set; }
    public string? Email { get; set; }
    public Guid? ExcludedId { get; set; }

    /// <summary>Part of a name or email, ignoring case.</summary>
    public string? SearchTerm { get; set; }

    public override IQueryable<User> ApplyFilters(IQueryable<User> query)
    {
        if (Id != null)
            query = query.Where(user => user.Id == Id);
        if (Email != null)
        {
            var normalized = User.NormalizeEmail(Email);
            query = query.Where(user => user.Email == normalized);
        }
        if (ExcludedId != null)
            query = query.Where(user => user.Id != ExcludedId);

        return query;
    }

    public override IQueryable<User> ApplySearch(IQueryable<User> query)
    {
        var term = SearchText(SearchTerm);
        return term.Length == 0 ? query : query.Where(user => user.FullName.ToLower().Contains(term) || user.Email.Contains(term));
    }

    public override IQueryable<User> ApplySorting(IQueryable<User> query) => query.OrderBy(user => user.FullName).ThenBy(user => user.Id);
}
