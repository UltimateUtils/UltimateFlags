using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.Managers;
using UltimateFlags.Configuration.Utils;
using UltimateFlags.Converters;
using UltimatePagination;
using UltimatePagination.Abstraction;

namespace UltimateFlags.Configuration.Services;

internal class FlagQueryService : IFlagQueryService
{
    private readonly ILogger<FlagQueryService> _logger;

    private readonly IFlagManager _flagManager;

    public FlagQueryService(
        ILogger<FlagQueryService> logger,
        IFlagManager flagManager)
    {
        _logger = logger;
        _flagManager = flagManager;
    }

    public FlagResponse? Get(Guid id)
    {
        return _flagManager.Read(id)?.ToContract();
    }

    public FlagResponse GetRequired(Guid id)
    {
        Flag foundEntity =
            _flagManager.Read(id)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagQueryService)}.{nameof(GetRequired)}(id)",
            };

        return foundEntity.ToContract();
    }

    public FlagResponse? Get(string name, Guid? parentId)
    {
        return _flagManager.Read(name, parentId)?.ToContract();
    }

    public FlagResponse GetRequired(string name, Guid? parentId)
    {
        Flag foundEntity =
            _flagManager.Read(name, parentId)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagQueryService)}.{nameof(GetRequired)}(name, parentId)",
            };

        return foundEntity.ToContract();
    }

    public FlagResponse? Get(string key)
    {
        return _flagManager.Read(key)?.ToContract();
    }

    public FlagResponse GetRequired(string key)
    {
        Flag foundEntity =
            _flagManager.Read(key)
            ?? throw new FlagNotFound
            {
                Area = $"{nameof(FlagQueryService)}.{nameof(GetRequired)}(key)",
            };

        return foundEntity.ToContract();
    }

    public IPagedList<FlagResponse> GetAllDeleted(int pageNumber = 1, int pageSize = 20)
    {
        if (!_IsValidPaginationInfo(pageNumber, pageSize))
        {
            throw new InvalidPaginationInfo
            {
                Area = $"{nameof(FlagQueryService)}.{nameof(GetAllDeleted)}(pageNumber, pageSize)",
            };
        }

        IPagedList<Flag> deletedEntities = _flagManager.GetAllDeleted(pageNumber, pageSize);

        return deletedEntities.Convert(entity => entity.ToContract());
    }

    public IPagedList<FlagResponse> List(
        string? searchString = null,
        bool? isOn = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        if (!_IsValidPaginationInfo(pageNumber, pageSize))
        {
            throw new InvalidPaginationInfo
            {
                Area = $"{nameof(FlagQueryService)}.{nameof(List)}(searchString, isOn, pageNumber, pageSize)",
            };
        }

        IPagedList<Flag> foundEntities =
            _flagManager
                .List(
                    searchString,
                    isOn,
                    pageNumber,
                    pageSize);

        return foundEntities.Convert(entity => entity.ToContract());
    }

    public Task<FlagResponse?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => Get(id), cancellationToken);
    }

    public Task<FlagResponse> GetRequiredAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => GetRequired(id), cancellationToken);
    }

    public Task<FlagResponse?> GetAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => Get(name, parentId), cancellationToken);
    }

    public Task<FlagResponse> GetRequiredAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => GetRequired(name, parentId), cancellationToken);
    }

    public Task<FlagResponse?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => Get(key), cancellationToken);
    }

    public Task<FlagResponse> GetRequiredAsync(string key, CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => GetRequired(key), cancellationToken);
    }

    public Task<IPagedList<FlagResponse>> GetAllDeletedAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => GetAllDeleted(pageNumber, pageSize), cancellationToken);
    }

    public Task<IPagedList<FlagResponse>> ListAsync(
        string? searchString = null,
        bool? isOn = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => List(searchString, isOn, pageNumber, pageSize), cancellationToken);
    }

    private static bool _IsValidPaginationInfo(int pageNumber, int pageSize)
    {
        return pageNumber > 0 && pageSize > 0;
    }
}
