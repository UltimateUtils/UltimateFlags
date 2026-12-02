using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.EF.Db;
using UltimatePagination;
using UltimatePagination.Abstraction;
using UltimatePagination.EF;
using UltimateUtils.Extensions;

namespace UltimateFlags.EF.Repositories;

public class FlagQueryRepository : IFlagQueryRepository
{
    private readonly ILogger<FlagQueryRepository> _logger;

    private readonly FlagDbContext _flagDbContext;

    public FlagQueryRepository(
        ILogger<FlagQueryRepository> logger,
        FlagDbContext flagDbContext)
    {
        _logger = logger;
        _flagDbContext = flagDbContext;
    }

    public Flag? Read(Guid id, bool? deleted = false, bool includeParent = false)
    {
        IQueryable<Flag> flagsQuery =
            includeParent
                ? _flagDbContext.Flags.AsNoTracking().Include(flag => flag.Parent)
                : _flagDbContext.Flags.AsNoTracking();

        return
            deleted is null
                ? flagsQuery
                    .IgnoreQueryFilters()
                    .FirstOrDefault(flag => flag.Id == id)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .FirstOrDefault(flag => flag.Id == id && flag.DeletedAt.HasValue)
                    : flagsQuery
                        .FirstOrDefault(flag => flag.Id == id);
    }

    public Flag? Read(string key)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .FirstOrDefault(
                    flag =>
                        flag.Key == key);
    }

    public Flag? Read(string name, Guid? parentId)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .FirstOrDefault(
                    flag =>
                        flag.Name == name
                        && flag.ParentId == parentId);
    }

    public IQueryable<Flag> ReadAll(IEnumerable<string> keys)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .Where(flag => keys.Contains(flag.Key));
    }

    public IQueryable<Flag> ReadAll(Guid? parentId, bool? deleted = false)
    {
        IQueryable<Flag> flagsQuery = _flagDbContext.Flags.AsNoTracking();

        return
            deleted is null
                ? flagsQuery
                    .IgnoreQueryFilters()
                    .Where(flag => flag.ParentId == parentId)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .Where(flag => flag.ParentId == parentId && flag.DeletedAt.HasValue)
                    : flagsQuery
                        .Where(flag => flag.ParentId == parentId);
    }

    public IQueryable<Flag> ReadAllDeleted(DateTime? fromInclusive = null, DateTime? toInclusive = null)
    {
        return
            _flagDbContext
                .Flags
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(
                    flag =>
                        flag.DeletedAt.HasValue
                        && (fromInclusive == null || flag.DeletedAt.Value >= fromInclusive)
                        && (toInclusive == null || flag.DeletedAt.Value <= toInclusive));
    }

    public IPagedList<Flag> List(string? searchString, bool? isOn, int pageNumber, int pageSize)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .Where(
                    flag =>
                        (isOn == null || flag.IsOn == isOn)
                        && (searchString.IsNullOrEmpty()
                            || flag.Name.Contains(searchString)))
                .OrderBy(flag => flag.Key)
                .Paginate(pageNumber, pageSize);
    }

    public bool Exists(Guid id, bool? deleted)
    {
        IQueryable<Flag> flagsQuery =
            _flagDbContext
                .Flags
                .AsNoTracking();

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().Any(flag => flag.Id == id)
                : deleted.Value
                    ? flagsQuery.IgnoreQueryFilters().Any(flag => flag.Id == id && flag.DeletedAt.HasValue)
                    : flagsQuery.Any(flag => flag.Id == id);
    }

    public bool Exists(string name, Guid? parentId, bool? deleted)
    {
        IQueryable<Flag> flagsQuery =
            _flagDbContext
                .Flags
                .AsNoTracking();

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().Any(flag => flag.Name == name && flag.ParentId == parentId)
                : deleted.Value
                    ? flagsQuery.IgnoreQueryFilters().Any(flag => flag.Name == name && flag.ParentId == parentId && flag.DeletedAt.HasValue)
                    : flagsQuery.Any(flag => flag.Name == name && flag.ParentId == parentId);
    }

    public Task<Flag?> ReadAsync(
        Guid id,
        bool? deleted,
        bool includeParent = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Flag> flagsQuery =
            includeParent
                ? _flagDbContext.Flags.AsNoTracking().Include(flag => flag.Parent)
                : _flagDbContext.Flags.AsNoTracking();

        return
            deleted is null
                ? flagsQuery
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(flag => flag.Id == id, cancellationToken)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(flag => flag.Id == id && flag.DeletedAt.HasValue, cancellationToken)
                    : flagsQuery
                        .FirstOrDefaultAsync(flag => flag.Id == id, cancellationToken);
    }

    public Task<Flag?> ReadAsync(string key, CancellationToken cancellationToken = default)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    flag =>
                        flag.Key == key,
                    cancellationToken);
    }

    public Task<Flag?> ReadAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    flag =>
                        flag.Name == name
                        && flag.ParentId == parentId,
                    cancellationToken);
    }

    public Task<IPagedList<Flag>> ListAsync(
        string? searchString,
        bool? isOn,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return
            _flagDbContext
                .Flags
                .AsNoTracking()
                .Where(
                    flag =>
                        (isOn == null || flag.IsOn == isOn)
                        && (searchString.IsNullOrEmpty()
                            || flag.Name.Contains(searchString)))
                .OrderBy(flag => flag.Key)
                .PaginateAsync(pageNumber, pageSize, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid id,
        bool? deleted,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Flag> flagsQuery =
            _flagDbContext
                .Flags
                .AsNoTracking();

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().AnyAsync(flag => flag.Id == id, cancellationToken)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .AnyAsync(flag => flag.Id == id && flag.DeletedAt.HasValue, cancellationToken)
                    : flagsQuery.AnyAsync(flag => flag.Id == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        string name,
        Guid? parentId,
        bool? deleted,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Flag> flagsQuery =
            _flagDbContext
                .Flags
                .AsNoTracking();

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().AnyAsync(flag => flag.Name == name && flag.ParentId == parentId, cancellationToken)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .AnyAsync(flag => flag.Name == name && flag.ParentId == parentId && flag.DeletedAt.HasValue, cancellationToken)
                    : flagsQuery
                        .AnyAsync(flag => flag.Name == name && flag.ParentId == parentId, cancellationToken);
    }
}
