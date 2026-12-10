using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Configuration.Config;
using UltimatePagination;
using UltimatePagination.Abstraction;
using UltimateUtils.Extensions;

namespace UltimateFlags.Configuration.Repositories;

/// <summary>
///     Reads the flags of the configuration, reloaded when the configuration changes.
/// </summary>
/// <remarks>
///     The read-only registration uses <see cref="ReadOnly.FlagQueryRepository" />, which runs the same queries over flags
///     that are read once at registration.
/// </remarks>
public class FlagQueryRepository : IFlagQueryRepository
{
    private readonly ILogger _logger;

    private readonly FlagsComplex _flagsComplex;

    public FlagQueryRepository(
        ILogger<FlagQueryRepository> logger,
        FlagsComplexProvider flagsComplexProvider)
        // Taken once per scope so a reload never changes the flags in the middle of a request.
        : this(logger, flagsComplexProvider.Current)
    {
    }

    // Protected, so dependency injection (which only considers public constructors) never picks it for this class.
    protected FlagQueryRepository(ILogger logger, FlagsComplex flagsComplex)
    {
        _logger = logger;
        _flagsComplex = flagsComplex;
    }

    public Flag? Read(Guid id, bool? deleted = false, bool includeParent = false)
    {
        Flag? found = _flagsComplex.ById.GetValueOrDefault(id);

        if (found is null || deleted is null)
        {
            return found;
        }

        return
            deleted.Value == found.DeletedAt.HasValue
                ? found
                : null;
    }

    public Flag? Read(string name, Guid? parentId)
    {
        Flag? found = _flagsComplex.ByName.GetValueOrDefault((name, parentId));

        return
            found is null || found.DeletedAt.HasValue
                ? null
                : found;
    }

    public Flag? Read(string key)
    {
        Flag? found = _flagsComplex.ByKey.GetValueOrDefault(key);

        return
            found is null || found.DeletedAt.HasValue
                ? null
                : found;
    }

    public IQueryable<Flag> ReadAll(IEnumerable<string> keys)
    {
        return _readAll().AsQueryable();

        // Missing and soft-deleted flags are skipped, as the EF query filter does,
        // so IsOn returns false for them instead of throwing.
        IEnumerable<Flag> _readAll()
        {
            foreach (string key in keys)
            {
                if (_flagsComplex.ByKey.TryGetValue(key, out Flag? flag) && !flag.DeletedAt.HasValue)
                {
                    yield return flag;
                }
            }
        }
    }

    public IQueryable<Flag> ReadAll(Guid? parentId, bool? deleted)
    {
        // todo - check algorithm
        // todo - improve performance - by adding ByParent to FlagsComplex

        return _getChildren().AsQueryable();

        IEnumerable<Flag> _getChildren()
        {
            foreach (Flag flag in _flagsComplex.All)
            {
                if ((deleted is null || deleted == flag.DeletedAt.HasValue) && flag.ParentId == parentId)
                {
                    yield return flag;
                }
            }
        }
    }

    public IQueryable<Flag> ReadAllDeleted(DateTime? fromInclusive = null, DateTime? toInclusive = null)
    {
        return _readAll().AsQueryable();

        // todo - improve with index tree
        IEnumerable<Flag> _readAll()
        {
            foreach (Flag flag in _flagsComplex.All)
            {
                if (!flag.DeletedAt.HasValue)
                    continue;

                if ((fromInclusive is null || fromInclusive <= flag.DeletedAt.Value)
                    && (toInclusive is null || flag.DeletedAt.Value <= toInclusive))
                {
                    yield return flag;
                }
            }
        }
    }

    public IPagedList<Flag> List(
        string? searchString,
        bool? isOn,
        int pageNumber,
        int pageSize)
    {
        return
            _flagsComplex
                .All
                .Where(f => !f.DeletedAt.HasValue)
                .Where(f => isOn == null || f.IsOn == isOn)
                .Where(f => searchString.IsNullOrEmpty() || f.Name.Contains(searchString))
                .OrderBy(flag => flag.Key)
                .Paginate(pageNumber, pageSize);
    }

    public bool Exists(Guid id, bool? deleted)
    {
        // todo - check algorithm

        Flag? found = _flagsComplex.ById.GetValueOrDefault(id);

        if (found is null)
            return false;

        return deleted is null
            || deleted == found.DeletedAt.HasValue;
    }

    public bool Exists(string name, Guid? parentId, bool? deleted)
    {
        // todo - check algorithm

        Flag? found = _flagsComplex.ByName.GetValueOrDefault((name, parentId));

        if (found is null)
            return false;

        return deleted is null
            || deleted == found.DeletedAt.HasValue;
    }
}
