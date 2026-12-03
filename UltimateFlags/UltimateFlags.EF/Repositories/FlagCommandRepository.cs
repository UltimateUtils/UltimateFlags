using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.EF.Db;
using UltimateFlags.Helpers;

namespace UltimateFlags.EF.Repositories;

public class FlagCommandRepository : IFlagCommandRepository
{
    private readonly ILogger<FlagCommandRepository> _logger;

    private readonly FlagDbContext _flagDbContext;

    public FlagCommandRepository(
        ILogger<FlagCommandRepository> logger,
        FlagDbContext flagDbContext)
    {
        _logger = logger;
        _flagDbContext = flagDbContext;
    }

    public Flag? Get(Guid id, bool? deleted = false, bool includeParent = false)
    {
        IQueryable<Flag> flagsQuery =
            includeParent
                ? _flagDbContext.Flags.Include(f => f.Parent)
                : _flagDbContext.Flags;

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().FirstOrDefault(f => f.Id == id)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .FirstOrDefault(
                            flag =>
                                flag.Id == id
                                && flag.DeletedAt.HasValue)
                    : flagsQuery.FirstOrDefault(flag => flag.Id == id);
    }

    public Flag? Get(string name, Guid? parentId)
    {
        return
            _flagDbContext
                .Flags
                .FirstOrDefault(
                    flag =>
                        flag.Name == name
                        && flag.ParentId == parentId);
    }

    public IQueryable<Flag> GetAll(Guid? parentId, bool? deleted)
    {
        IQueryable<Flag> flagsQuery = _flagDbContext.Flags;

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

    public Flag Create(Flag flag)
    {
        EntityEntry<Flag> created = _flagDbContext.Flags.Add(flag);

        return created.Entity;
    }

    public Flag Update(Flag flag, Guid? concurrencyToken = null)
    {
        if (concurrencyToken.HasValue)
        {
            _flagDbContext.Entry(flag).Property(p => p.ConcurrencyToken).OriginalValue = concurrencyToken.Value;
        }

        EntityEntry<Flag> updated = _flagDbContext.Flags.Update(flag);

        return updated.Entity;
    }

    public Flag Delete(Flag flag, Guid? concurrencyToken = null)
    {
        if (concurrencyToken.HasValue)
        {
            _flagDbContext.Entry(flag).Property(p => p.ConcurrencyToken).OriginalValue = concurrencyToken.Value;
        }

        EntityEntry<Flag> softDeleted = _flagDbContext.Flags.Update(flag.Deleted());

        return softDeleted.Entity;
    }

    public Flag Purge(Flag flag, Guid? concurrencyToken = null)
    {
        if (concurrencyToken.HasValue)
        {
            _flagDbContext.Entry(flag).Property(p => p.ConcurrencyToken).OriginalValue = concurrencyToken.Value;
        }

        EntityEntry<Flag> hardDeleted = _flagDbContext.Flags.Remove(flag);

        return hardDeleted.Entity;
    }

    public Flag Restore(Flag flag, Guid? concurrencyToken = null)
    {
        if (concurrencyToken.HasValue)
        {
            _flagDbContext.Entry(flag).Property(p => p.ConcurrencyToken).OriginalValue = concurrencyToken.Value;
        }

        EntityEntry<Flag> restored = _flagDbContext.Flags.Update(flag.Restored());

        return restored.Entity;
    }

    public int Enable(Guid id)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Id == id), true);
    }

    public int Enable(string key)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Key == key), true);
    }

    public int Enable(string name, Guid? parentId)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Name == name && f.ParentId == parentId), true);
    }

    public int Disable(Guid id)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Id == id), false);
    }

    public int Disable(string key)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Key == key), false);
    }

    public int Disable(string name, Guid? parentId)
    {
        return _SetIsOn(_flagDbContext.Flags.Where(f => f.Name == name && f.ParentId == parentId), false);
    }

    public int SaveChanges()
    {
        return _flagDbContext.SaveChanges();
    }

    public Task<Flag?> GetAsync(
        Guid id,
        bool? deleted,
        bool includeParent = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Flag> flagsQuery =
            includeParent
                ? _flagDbContext.Flags.Include(f => f.Parent)
                : _flagDbContext.Flags;

        return
            deleted is null
                ? flagsQuery.IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id, cancellationToken)
                : deleted.Value
                    ? flagsQuery
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(
                            flag =>
                                flag.Id == id
                                && flag.DeletedAt.HasValue,
                            cancellationToken)
                    : flagsQuery.FirstOrDefaultAsync(flag => flag.Id == id, cancellationToken);
    }

    public Task<Flag?> GetAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return
            _flagDbContext
                .Flags
                .FirstOrDefaultAsync(
                    flag =>
                        flag.Name == name
                        && flag.ParentId == parentId,
                    cancellationToken);
    }

    public async Task<Flag> CreateAsync(Flag flag, CancellationToken cancellationToken = default)
    {
        EntityEntry<Flag> created = await _flagDbContext.Flags.AddAsync(flag, cancellationToken);

        return created.Entity;
    }

    public Task<int> EnableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Id == id), true, cancellationToken);
    }

    public Task<int> EnableAsync(string key, CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Key == key), true, cancellationToken);
    }

    public Task<int> EnableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Name == name && f.ParentId == parentId), true, cancellationToken);
    }

    public Task<int> DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Id == id), false, cancellationToken);
    }

    public Task<int> DisableAsync(string key, CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Key == key), false, cancellationToken);
    }

    public Task<int> DisableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return _SetIsOnAsync(_flagDbContext.Flags.Where(f => f.Name == name && f.ParentId == parentId), false, cancellationToken);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _flagDbContext.SaveChangesAsync(cancellationToken);
    }

    // Bumps ConcurrencyToken and UpdatedAt only when IsOn actually changes (same rule as FlagHelper.Enabled/Disabled).
    // SET expressions are evaluated against the row's pre-update values, so f.IsOn below is the old value.
    private static int _SetIsOn(IQueryable<Flag> flags, bool isOn)
    {
        Guid concurrencyToken = Guid.NewGuid();
        DateTime utcNow = DateTime.UtcNow;

        return
            flags
                .ExecuteUpdate(
                    setters =>
                        setters
                            .SetProperty(f => f.ConcurrencyToken, f => f.IsOn == isOn ? f.ConcurrencyToken : concurrencyToken)
                            .SetProperty(f => f.UpdatedAt, f => f.IsOn == isOn ? f.UpdatedAt : utcNow)
                            .SetProperty(f => f.IsOn, isOn));
    }

    private static Task<int> _SetIsOnAsync(IQueryable<Flag> flags, bool isOn, CancellationToken cancellationToken)
    {
        Guid concurrencyToken = Guid.NewGuid();
        DateTime utcNow = DateTime.UtcNow;

        return
            flags
                .ExecuteUpdateAsync(
                    setters =>
                        setters
                            .SetProperty(f => f.ConcurrencyToken, f => f.IsOn == isOn ? f.ConcurrencyToken : concurrencyToken)
                            .SetProperty(f => f.UpdatedAt, f => f.IsOn == isOn ? f.UpdatedAt : utcNow)
                            .SetProperty(f => f.IsOn, isOn),
                    cancellationToken);
    }
}
