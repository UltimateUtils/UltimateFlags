using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Configuration.Repositories;
using UltimateFlags.Helpers;
using UltimatePagination;
using UltimatePagination.Abstraction;

namespace UltimateFlags.Configuration.Managers;

internal class FlagManager : IFlagManager
{
    private readonly ILogger<FlagManager> _logger;

    private readonly IFlagQueryRepository _flagQueryRepository;

    public FlagManager(
        ILogger<FlagManager> logger,
        IFlagQueryRepository flagQueryRepository)
    {
        _logger = logger;
        _flagQueryRepository = flagQueryRepository;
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
}
