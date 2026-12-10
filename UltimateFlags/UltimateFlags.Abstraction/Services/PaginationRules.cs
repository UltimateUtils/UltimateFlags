namespace UltimateFlags.Abstraction.Services;

/// <summary>
///     The single rule for the page number and page size of the paged queries (<c>List</c> and <c>GetAllDeleted</c>).
/// </summary>
public static class PaginationRules
{
    /// <summary>
    ///     The largest page size accepted, so one call cannot load every FLAG at once.
    /// </summary>
    public const int MaxPageSize = 1000;

    public static string ErrorMessage { get; } = $"pageNumber must be 1 or greater, and pageSize must be between 1 and {MaxPageSize}.";

    public static bool IsValid(int pageNumber, int pageSize)
    {
        return pageNumber > 0 && pageSize > 0 && pageSize <= MaxPageSize;
    }
}
