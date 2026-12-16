using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimatePagination.Abstraction;

namespace UltimateFlags.Abstraction.Services;

public interface IFlagQueryService
{
    /// <summary>
    ///     Retrieves a FLAG by the ID.
    /// </summary>
    /// <param name="id">ID</param>
    /// <returns>Response contract if found / null if not found</returns>
    public FlagResponse? Get(Guid id);

    /// <summary>
    ///     Retrieves a FLAG by ID.
    /// </summary>
    /// <param name="id">ID</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the ID does not exist.
    /// </exception>
    public FlagResponse GetRequired(Guid id);

    /// <summary>
    ///     Retrieves a FLAG by NAME and ParentId.
    /// </summary>
    /// <param name="name">NAME</param>
    /// <param name="parentId">ParentId</param>
    /// <returns>Response contract if found / null if not found</returns>
    public FlagResponse? Get(string name, Guid? parentId);

    /// <summary>
    ///     Retrieves a FLAG by NAME and ParentId.
    /// </summary>
    /// <param name="name">NAME</param>
    /// <param name="parentId">ParentId</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the NAME and ParentId does not exist.
    /// </exception>
    public FlagResponse GetRequired(string name, Guid? parentId);

    /// <summary>
    ///     Retrieves a FLAG by KEY.
    /// </summary>
    /// <param name="key">KEY</param>
    /// <returns>Response contract if found / null if not found</returns>
    public FlagResponse? Get(string key);

    /// <summary>
    ///     Retrieves a FLAG by KEY.
    /// </summary>
    /// <param name="key">KEY</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the KEY does not exist.
    /// </exception>
    public FlagResponse GetRequired(string key);

    /// <summary>
    ///     Retrieves deleted FLAGs
    /// </summary>
    /// <param name="pageNumber">PageNumber</param>
    /// <param name="pageSize">PageSize</param>
    /// <returns>PagedList of deleted FLAGs</returns>
    /// <exception cref="InvalidPaginationInfo">
    ///     InvalidPaginationInfo will be thrown when the page number is less than 1,
    ///     or the page size is less than 1 or greater than <see cref="PaginationRules.MaxPageSize" />.
    /// </exception>
    public IPagedList<FlagResponse> GetAllDeleted(int pageNumber = 1, int pageSize = 20);

    /// <summary>
    ///     Searches and retrieves FLAGs.
    /// </summary>
    /// <remarks>
    ///     When the search string is passed in, FLAGs whose NAME contains it are returned.
    ///     Soft-deleted FLAGs are excluded. Results are ordered by KEY.
    /// </remarks>
    /// <param name="searchString">Search string</param>
    /// <param name="isOn">Filters by the FLAG's own IsOn value; ancestors are not taken into account</param>
    /// <param name="pageNumber">Page Number</param>
    /// <param name="pageSize">Page Size</param>
    /// <returns>Response contracts</returns>
    /// <exception cref="InvalidPaginationInfo">
    ///     InvalidPaginationInfo will be thrown when the page number is less than 1,
    ///     or the page size is less than 1 or greater than <see cref="PaginationRules.MaxPageSize" />.
    /// </exception>
    public IPagedList<FlagResponse> List(
        string? searchString = null,
        bool? isOn = null,
        int pageNumber = 1,
        int pageSize = 20);

    /// <summary>
    ///     Retrieves a FLAG by the ID.
    /// </summary>
    /// <param name="id">ID</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract if found / null if not found</returns>
    public Task<FlagResponse?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a FLAG by ID.
    /// </summary>
    /// <param name="id">ID</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the ID does not exist.
    /// </exception>
    public Task<FlagResponse> GetRequiredAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a FLAG by NAME and ParentId.
    /// </summary>
    /// <param name="name">NAME</param>
    /// <param name="parentId">ParentId</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract if found / null if not found</returns>
    public Task<FlagResponse?> GetAsync(string name, Guid? parentId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a FLAG by NAME and ParentId.
    /// </summary>
    /// <param name="name">NAME</param>
    /// <param name="parentId">ParentId</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the NAME and ParentId does not exist.
    /// </exception>
    public Task<FlagResponse> GetRequiredAsync(string name, Guid? parentId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a FLAG by KEY.
    /// </summary>
    /// <param name="key">KEY</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract if found / null if not found</returns>
    public Task<FlagResponse?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a FLAG by KEY.
    /// </summary>
    /// <param name="key">KEY</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contract</returns>
    /// <exception cref="FlagNotFound">
    ///     FlagNotFound will be thrown when the FLAG with the KEY does not exist.
    /// </exception>
    public Task<FlagResponse> GetRequiredAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves deleted FLAGs
    /// </summary>
    /// <param name="pageNumber">PageNumber</param>
    /// <param name="pageSize">PageSize</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>PagedList of deleted FLAGs</returns>
    /// <exception cref="InvalidPaginationInfo">
    ///     InvalidPaginationInfo will be thrown when the page number is less than 1,
    ///     or the page size is less than 1 or greater than <see cref="PaginationRules.MaxPageSize" />.
    /// </exception>
    public Task<IPagedList<FlagResponse>> GetAllDeletedAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Searches and retrieves FLAGs.
    /// </summary>
    /// <remarks>
    ///     When the search string is passed in, FLAGs whose NAME contains it are returned.
    ///     Soft-deleted FLAGs are excluded. Results are ordered by KEY.
    /// </remarks>
    /// <param name="searchString">Search string</param>
    /// <param name="isOn">Filters by the FLAG's own IsOn value; ancestors are not taken into account</param>
    /// <param name="pageNumber">Page Number</param>
    /// <param name="pageSize">Page Size</param>
    /// <param name="cancellationToken">CancellationToken</param>
    /// <returns>Response contracts</returns>
    /// <exception cref="InvalidPaginationInfo">
    ///     InvalidPaginationInfo will be thrown when the page number is less than 1,
    ///     or the page size is less than 1 or greater than <see cref="PaginationRules.MaxPageSize" />.
    /// </exception>
    public Task<IPagedList<FlagResponse>> ListAsync(
        string? searchString = null,
        bool? isOn = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}
