using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Exceptions.ServerFaults;
using UltimateFlags.EF.Db;
using UltimateFlags.EF.Repositories;
using UltimateFlags.Helpers;
using UltimatePagination;
using UltimatePagination.Abstraction;
using UltimatePagination.EF;

namespace UltimateFlags.EF.Managers;

internal class FlagManager : IFlagManager
{
    private readonly ILogger<FlagManager> _logger;

    private readonly IFlagQueryRepository _flagQueryRepository;

    private readonly IFlagCommandRepository _flagCommandRepository;

    private readonly FlagCacheInvalidator _flagCacheInvalidator;

    private readonly FlagDbContext _flagDbContext;

    public FlagManager(
        ILogger<FlagManager> logger,
        IFlagQueryRepository flagQueryRepository,
        IFlagCommandRepository flagCommandRepository,
        FlagCacheInvalidator flagCacheInvalidator,
        FlagDbContext flagDbContext)
    {
        _logger = logger;
        _flagQueryRepository = flagQueryRepository;
        _flagCommandRepository = flagCommandRepository;
        _flagCacheInvalidator = flagCacheInvalidator;
        _flagDbContext = flagDbContext;
    }

    public Flag Create(Flag entity)
    {
        return _flagCommandRepository.Create(entity);
    }

    public Flag? Read(Guid id, bool? deleted = false)
    {
        return _flagQueryRepository.Read(id, deleted);
    }

    public Flag? Read(string name, Guid? parentId)
    {
        return _flagQueryRepository.Read(name, parentId);
    }

    public Flag? Read(string key)
    {
        return _flagQueryRepository.Read(key);
    }

    public IPagedList<Flag> GetAllDeleted(int pageNumber, int pageSize)
    {
        return
            _flagQueryRepository
                .ReadAllDeleted()
                .Paginate(pageNumber, pageSize);
    }

    public IPagedList<Flag> List(
        string? searchString,
        bool? isOn,
        int pageNumber,
        int pageSize)
    {
        return
            _flagQueryRepository
                .List(
                    searchString,
                    isOn,
                    pageNumber,
                    pageSize);
    }

    public Flag Update(Guid id, FlagUpdateRequest updateRequest)
    {
        Flag entity =
            _flagCommandRepository.Get(id)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Update)}(id, contract)",
            };

        return _flagCommandRepository.Update(entity.UpdatedFrom(updateRequest), updateRequest.ConcurrencyToken);
    }

    public List<Flag> Delete(Guid id, Guid? concurrencyToken = null)
    {
        // need to enumerate here
        return [.. _Delete(id, concurrencyToken)];
    }

    public List<Flag> Purge(Guid id, Guid? concurrencyToken = null)
    {
        // need to enumerate here
        return [.. _Purge(id, concurrencyToken)];
    }

    public List<Flag> Restore(Guid id, Guid? concurrencyToken = null)
    {
        // need to enumerate here
        return [.. _Restore(id, concurrencyToken)];
    }

    public bool Exists(Guid id, bool? deleted = false)
    {
        return _flagQueryRepository.Exists(id, deleted);
    }

    public bool Exists(
        string name,
        Guid? parentId,
        bool? deleted = false)
    {
        return _flagQueryRepository.Exists(name, parentId, deleted);
    }

    public void Enable(Guid id)
    {
        int enabledCount = _flagCommandRepository.Enable(id);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(id);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Enable)}(id)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Enable)}(id)",
        };
    }

    public void Enable(string key)
    {
        int enabledCount = _flagCommandRepository.Enable(key);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(key);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Enable)}(key)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Enable)}(key)",
        };
    }

    public void Enable(string name, Guid? parentId)
    {
        int enabledCount = _flagCommandRepository.Enable(name, parentId);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(name, parentId);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Enable)}(name, parentId)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Enable)}(name, parentId)",
        };
    }

    public void Disable(Guid id)
    {
        int disabledCount = _flagCommandRepository.Disable(id);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(id);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Disable)}(id)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Disable)}(id)",
        };
    }

    public void Disable(string key)
    {
        int disabledCount = _flagCommandRepository.Disable(key);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(key);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Disable)}(key)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Disable)}(key)",
        };
    }

    public void Disable(string name, Guid? parentId)
    {
        int disabledCount = _flagCommandRepository.Disable(name, parentId);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = _flagQueryRepository.Read(name, parentId);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(Disable)}(name, parentId)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(Disable)}(name, parentId)",
        };
    }

    public bool IsOn(string key)
    {
        string[] ancestorKeys = [.. key.GetAncestorKeys(inclusive: true)];

        bool[] isOns =
        [
            .. _flagQueryRepository
                .ReadAll(ancestorKeys)
                /*.Where(x => x.IsOn)*/ // todo - performance check
                .Select(x => x.IsOn)
        ];

        return isOns.Length == ancestorKeys.Length
            && isOns.All(isOn => isOn);
    }

    public int SaveChanges()
    {
        try
        {
            int savedCount = _flagCommandRepository.SaveChanges();

            if (savedCount > 0)
                _InvalidateCache();

            return savedCount;
        }
        catch (DbUpdateConcurrencyException e)
        {
            _logger.LogWarning(e, "{ErrorMessage}", e.Message);

            throw new ConcurrencyConflict(null, e)
            {
                Area = $"{nameof(FlagManager)}.{nameof(SaveChanges)}()",
            };
        }
        catch (DbUpdateException e)
        {
            if (_GetAddedFlags(e).Any(flag => _flagQueryRepository.Exists(flag.Name, flag.ParentId, deleted: null)))
            {
                _logger.LogWarning(e, "{ErrorMessage}", e.Message);

                throw new FlagDuplicateFound(null, e)
                {
                    Area = $"{nameof(FlagManager)}.{nameof(SaveChanges)}()",
                };
            }

            // Not a duplicate: rethrown so the caller can wrap it in its operation's ServerFault.
            throw;
        }
    }

    public async Task<Flag> CreateAsync(Flag entity, CancellationToken cancellationToken = default)
    {
        return await _flagCommandRepository.CreateAsync(entity, cancellationToken);
    }

    public async Task<Flag?> ReadAsync(Guid id, bool? deleted, CancellationToken cancellationToken = default)
    {
        return await _flagQueryRepository.ReadAsync(id, deleted, cancellationToken: cancellationToken);
    }

    public async Task<Flag?> ReadAsync(string name, Guid? parentId, CancellationToken cancellationToken = default)
    {
        return await _flagQueryRepository.ReadAsync(name, parentId, cancellationToken);
    }

    public async Task<Flag?> ReadAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _flagQueryRepository.ReadAsync(key, cancellationToken);
    }

    public async Task<IPagedList<Flag>> GetAllDeletedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return
            await
                _flagQueryRepository
                    .ReadAllDeleted()
                    .PaginateAsync(pageNumber, pageSize, cancellationToken);
    }

    public Task<IPagedList<Flag>> ListAsync(
        string? searchString,
        bool? isOn,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return
            _flagQueryRepository
                .ListAsync(
                    searchString,
                    isOn,
                    pageNumber,
                    pageSize,
                    cancellationToken);
    }

    public async Task<Flag> UpdateAsync(
        Guid id,
        FlagUpdateRequest updateRequest,
        CancellationToken cancellationToken = default)
    {
        Flag entity =
            await _flagCommandRepository.GetAsync(id, cancellationToken: cancellationToken)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(UpdateAsync)}(id, contract)",
            };

        return _flagCommandRepository.Update(entity.UpdatedFrom(updateRequest), updateRequest.ConcurrencyToken);
    }

    public async Task<List<Flag>> DeleteAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        // todo - async enumerable
        IEnumerable<Flag> deleted = await _DeleteAsync(id, concurrencyToken, cancellationToken);

        // need to enumerate here
        return [.. deleted];
    }

    public async Task<List<Flag>> PurgeAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        // todo - async enumerable
        IEnumerable<Flag> purged = await _PurgeAsync(id, concurrencyToken, cancellationToken);

        // need to enumerate here
        return [.. purged];
    }

    public async Task<List<Flag>> RestoreAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        // todo - async enumerable
        IEnumerable<Flag> restored = await _RestoreAsync(id, concurrencyToken, cancellationToken);

        // need to enumerate here
        return [.. restored];
    }

    public async Task<bool> ExistsAsync(
        Guid id,
        bool? deleted,
        CancellationToken cancellationToken = default)
    {
        return await _flagQueryRepository.ExistsAsync(id, deleted, cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        string name,
        Guid? parentId,
        bool? deleted,
        CancellationToken cancellationToken = default)
    {
        return await _flagQueryRepository.ExistsAsync(name, parentId, deleted, cancellationToken);
    }

    public async Task EnableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        int enabledCount = await _flagCommandRepository.EnableAsync(id, cancellationToken);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(id, cancellationToken: cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(id)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(id)",
        };
    }

    public async Task EnableAsync(string key, CancellationToken cancellationToken = default)
    {
        int enabledCount = await _flagCommandRepository.EnableAsync(key, cancellationToken);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(key, cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(key)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(key)",
        };
    }

    public async Task EnableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        int enabledCount = await _flagCommandRepository.EnableAsync(name, parentId, cancellationToken);

        if (enabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(name, parentId, cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(name, parentId)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(EnableAsync)}(name, parentId)",
        };
    }

    public async Task DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        int disabledCount = await _flagCommandRepository.DisableAsync(id, cancellationToken);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(id, cancellationToken: cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(id)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(id)",
        };
    }

    public async Task DisableAsync(string key, CancellationToken cancellationToken = default)
    {
        int disabledCount = await _flagCommandRepository.DisableAsync(key, cancellationToken);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(key, cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(key)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(key)",
        };
    }

    public async Task DisableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        int disabledCount = await _flagCommandRepository.DisableAsync(name, parentId, cancellationToken);

        if (disabledCount == 1)
        {
            _InvalidateCache();
            return;
        }

        Flag? flag = await _flagQueryRepository.ReadAsync(name, parentId, cancellationToken);

        if (flag is null)
        {
            throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(name, parentId)",
            };
        }

        throw new FlagUpdateFailed
        {
            Area = $"{nameof(FlagManager)}.{nameof(DisableAsync)}(name, parentId)",
        };
    }

    public async Task<bool> IsOnAsync(string key, CancellationToken cancellationToken = default)
    {
        string[] ancestorKeys = [.. key.GetAncestorKeys(inclusive: true)];

        bool[] isOns =
            await _flagQueryRepository
                .ReadAll(ancestorKeys)
                /*.Where(x => x.IsOn)*/ // todo - performance check
                .Select(x => x.IsOn)
                .ToArrayAsync(cancellationToken);

        return isOns.Length == ancestorKeys.Length
            && isOns.All(isOn => isOn);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int savedCount = await _flagCommandRepository.SaveChangesAsync(cancellationToken);

            if (savedCount > 0)
                _InvalidateCache();

            return savedCount;
        }
        catch (DbUpdateConcurrencyException e)
        {
            _logger.LogWarning(e, "{ErrorMessage}", e.Message);

            throw new ConcurrencyConflict(null, e)
            {
                Area = $"{nameof(FlagManager)}.{nameof(SaveChangesAsync)}()",
            };
        }
        catch (DbUpdateException e)
        {
            foreach (Flag flag in _GetAddedFlags(e))
            {
                if (await _flagQueryRepository.ExistsAsync(flag.Name, flag.ParentId, deleted: null, cancellationToken))
                {
                    _logger.LogWarning(e, "{ErrorMessage}", e.Message);

                    throw new FlagDuplicateFound(null, e)
                    {
                        Area = $"{nameof(FlagManager)}.{nameof(SaveChangesAsync)}()",
                    };
                }
            }

            // Not a duplicate: rethrown so the caller can wrap it in its operation's ServerFault.
            throw;
        }
    }

    // Any write can change the IsOn result of the written flag and of every key below it (and creating a flag can turn
    // a cached "missing => false" into true), so the whole in-process IsOn cache is cleared rather than single keys.
    // Inside an application transaction it is cleared again when the transaction commits (see FlagCacheInvalidator).
    // Other processes sharing the DB still see their own cached values until CacheTimeLimitInSec expires.
    private void _InvalidateCache()
    {
        _flagCacheInvalidator.Invalidate(_flagDbContext);
    }

    // A failed insert whose (Name, ParentId) now exists in the DB lost a race with a concurrent create.
    // Checked by re-querying rather than parsing provider-specific error codes.
    private static IEnumerable<Flag> _GetAddedFlags(DbUpdateException e)
    {
        return
            e.Entries
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => entry.Entity)
                .OfType<Flag>();
    }

    private IEnumerable<Flag> _Delete(Guid id, Guid? concurrencyToken)
    {
        Flag rootToDelete =
            _flagCommandRepository.Get(id, deleted: false)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Delete)}(id, concurrencyToken)",
            };

        Flag deletedRoot = _flagCommandRepository.Delete(rootToDelete, concurrencyToken);

        yield return deletedRoot;

        IEnumerable<Flag> secondGeneration = _flagCommandRepository.GetAll(parentId: deletedRoot.Id, deleted: false);
        Queue<Flag> flagsToDelete = new(secondGeneration);

        while (flagsToDelete.Count > 0)
        {
            Flag curr = flagsToDelete.Dequeue();
            Flag deleted = _flagCommandRepository.Delete(curr);

            yield return deleted;

            IEnumerable<Flag> nextGeneration = _flagCommandRepository.GetAll(parentId: deleted.Id, deleted: false);

            // todo - improve with PushRange()
            foreach (Flag nextFlag in nextGeneration)
            {
                flagsToDelete.Enqueue(nextFlag);
            }
        }
    }

    private async Task<IEnumerable<Flag>> _DeleteAsync(Guid id, Guid? concurrencyToken, CancellationToken cancellationToken = default)
    {
        Flag rootToDelete =
            await _flagCommandRepository.GetAsync(id, deleted: false, cancellationToken: cancellationToken)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_DeleteAsync)}(id, concurrencyToken)",
            };

        Flag deletedRoot = _flagCommandRepository.Delete(rootToDelete, concurrencyToken);

        List<Flag> ret = [deletedRoot];

        Flag[] secondGeneration = await _flagCommandRepository.GetAll(parentId: deletedRoot.Id, deleted: false).ToArrayAsync(cancellationToken);
        Queue<Flag> flagsToDelete = new(secondGeneration);

        while (flagsToDelete.Count > 0)
        {
            Flag curr = flagsToDelete.Dequeue();
            Flag deleted = _flagCommandRepository.Delete(curr);

            ret.Add(deleted);

            Flag[] nextGeneration = await _flagCommandRepository.GetAll(parentId: deleted.Id, deleted: false).ToArrayAsync(cancellationToken);

            // todo - improve with PushRange()
            foreach (Flag nextFlag in nextGeneration)
            {
                flagsToDelete.Enqueue(nextFlag);
            }
        }

        return ret;
    }

    private IEnumerable<Flag> _Purge(Guid id, Guid? concurrencyToken)
    {
        Flag rootToDelete =
            _flagQueryRepository.Read(id, deleted: null)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Purge)}(id, concurrencyToken)",
            };

        if (!rootToDelete.DeletedAt.HasValue)
        {
            throw new FlagNotDeleted
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Purge)}(id, concurrencyToken)",
            };
        }

        Flag purgedRoot = _flagCommandRepository.Purge(rootToDelete, concurrencyToken);

        yield return purgedRoot;

        IEnumerable<Flag> secondGeneration = _flagCommandRepository.GetAll(parentId: purgedRoot.Id, deleted: true);
        Queue<Flag> flagsToPurge = new(secondGeneration);

        while (flagsToPurge.Count > 0)
        {
            Flag curr = flagsToPurge.Dequeue();
            Flag purged = _flagCommandRepository.Purge(curr);

            yield return purged;

            IEnumerable<Flag> nextGeneration = _flagCommandRepository.GetAll(parentId: purged.Id, deleted: true);

            // todo - improve with PushRange()
            foreach (Flag nextFlag in nextGeneration)
            {
                flagsToPurge.Enqueue(nextFlag);
            }
        }
    }

    private async Task<IEnumerable<Flag>> _PurgeAsync(Guid id, Guid? concurrencyToken, CancellationToken cancellationToken = default)
    {
        Flag rootToDelete =
            await _flagQueryRepository.ReadAsync(id, deleted: null, cancellationToken: cancellationToken)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_PurgeAsync)}(id, concurrencyToken)",
            };

        if (!rootToDelete.DeletedAt.HasValue)
        {
            throw new FlagNotDeleted
            {
                Area = $"{nameof(FlagManager)}.{nameof(_PurgeAsync)}(id, concurrencyToken)",
            };
        }

        Flag purgedRoot = _flagCommandRepository.Purge(rootToDelete, concurrencyToken);

        List<Flag> ret = [purgedRoot];

        Flag[] secondGeneration = await _flagCommandRepository.GetAll(parentId: purgedRoot.Id, deleted: true).ToArrayAsync(cancellationToken);
        Queue<Flag> flagsToPurge = new(secondGeneration);

        while (flagsToPurge.Count > 0)
        {
            Flag curr = flagsToPurge.Dequeue();
            Flag purged = _flagCommandRepository.Purge(curr);

            ret.Add(purged);

            Flag[] nextGeneration = await _flagCommandRepository.GetAll(parentId: purged.Id, deleted: true).ToArrayAsync(cancellationToken);

            // todo - improve with PushRange()
            foreach (Flag nextFlag in nextGeneration)
            {
                flagsToPurge.Enqueue(nextFlag);
            }
        }

        return ret;
    }

    private IEnumerable<Flag> _Restore(Guid id, Guid? concurrencyToken = null)
    {
        Flag leafToRestore =
            _flagCommandRepository.Get(id, deleted: null)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Restore)}(id, concurrencyToken)",
            };

        if (!leafToRestore.DeletedAt.HasValue)
        {
            throw new FlagNotDeleted
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Restore)}(id, concurrencyToken)",
            };
        }

        Flag restoreResponse = _flagCommandRepository.Restore(leafToRestore, concurrencyToken);

        yield return restoreResponse;

        Flag restoredLeaf =
            _flagCommandRepository.Get(restoreResponse.Id, deleted: null, includeParent: true)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_Restore)}(id, concurrencyToken)",
            };

        foreach (Flag ancestor in _restoreAncestors(restoredLeaf))
        {
            yield return ancestor;
        }

        yield break;

        IEnumerable<Flag> _restoreAncestors(Flag curr)
        {
            while (curr.Parent is { DeletedAt: not null })
            {
                Flag restored = _flagCommandRepository.Restore(curr.Parent);
                yield return restored;

                curr =
                    _flagCommandRepository.Get(restored.Id, deleted: null, includeParent: true)
                    ?? throw new FlagNotFound
                    {
                        Area = $"{nameof(FlagManager)}.{nameof(_Restore)}(id, concurrencyToken)",
                    };
            }
        }
    }

    private async Task<IEnumerable<Flag>> _RestoreAsync(Guid id, Guid? concurrencyToken = null, CancellationToken cancellationToken = default)
    {
        Flag leafToRestore =
            await _flagCommandRepository.GetAsync(id, deleted: null, cancellationToken: cancellationToken)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_RestoreAsync)}(id, concurrencyToken)",
            };

        if (!leafToRestore.DeletedAt.HasValue)
        {
            throw new FlagNotDeleted
            {
                Area = $"{nameof(FlagManager)}.{nameof(_RestoreAsync)}(id, concurrencyToken)",
            };
        }

        Flag restoreResponse = _flagCommandRepository.Restore(leafToRestore, concurrencyToken);

        List<Flag> ret = [restoreResponse];

        Flag restoredLeaf =
            await _flagCommandRepository.GetAsync(restoreResponse.Id, deleted: null, includeParent: true, cancellationToken)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagManager)}.{nameof(_RestoreAsync)}(id, concurrencyToken)",
            };

        foreach (Flag ancestor in _restoreAncestors(restoredLeaf))
        {
            ret.Add(ancestor);
        }

        return ret;

        // todo - async enumerable
        IEnumerable<Flag> _restoreAncestors(Flag curr)
        {
            while (curr.Parent is { DeletedAt: not null })
            {
                Flag restored = _flagCommandRepository.Restore(curr.Parent);
                yield return restored;

                curr =
                    _flagCommandRepository.Get(restored.Id, deleted: null, includeParent: true)
                    ?? throw new FlagNotFound
                    {
                        Area = $"{nameof(FlagManager)}.{nameof(_RestoreAsync)}(id, concurrencyToken)",
                    };
            }
        }
    }
}
