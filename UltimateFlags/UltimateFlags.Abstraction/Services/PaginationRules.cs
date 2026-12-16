namespace UltimateFlags.Abstraction.Services;

/// <summary>
///     The single rule for the page number and page size that <see cref="IFlagQueryService" /> takes.
///     The page size has an upper bound so that one call cannot read every FLAG at once.
/// </summary>
public static class PaginationRules
{
    public const int MaxPageSize = 1000;

    public static readonly string ErrorMessage =
        $"Page number must be 1 or greater, and page size must be between 1 and {MaxPageSize}.";

    public static bool IsValid(int pageNumber, int pageSize)
    {
        return
            pageNumber > 0
            && pageSize is > 0 and <= MaxPageSize;
    }
}
