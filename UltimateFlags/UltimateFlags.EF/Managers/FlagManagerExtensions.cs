using Microsoft.EntityFrameworkCore;
using UltimateFlags.Abstraction.Exceptions;

namespace UltimateFlags.EF.Managers;

internal static class FlagManagerExtensions
{
    /// <summary>
    ///     Saves the pending changes and throws the operation's <see cref="ServerFault"/>
    ///     when nothing was saved or the DB rejected the save.
    ///     A rejected save's <see cref="DbUpdateException"/> becomes the fault's InnerException.
    ///     Client faults from <see cref="IFlagManager.SaveChanges"/> (ConcurrencyConflict, FlagDuplicateFound) pass through.
    /// </summary>
    public static int SaveChangesOrThrow(
        this IFlagManager flagManager,
        Func<Exception?, ServerFault> createFault)
    {
        int savedCount;

        try
        {
            savedCount = flagManager.SaveChanges();
        }
        catch (DbUpdateException e)
        {
            throw createFault(e);
        }

        return
            savedCount > 0
                ? savedCount
                : throw createFault(null);
    }

    /// <inheritdoc cref="SaveChangesOrThrow" />
    public static async Task<int> SaveChangesOrThrowAsync(
        this IFlagManager flagManager,
        Func<Exception?, ServerFault> createFault,
        CancellationToken cancellationToken = default)
    {
        int savedCount;

        try
        {
            savedCount = await flagManager.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e)
        {
            throw createFault(e);
        }

        return
            savedCount > 0
                ? savedCount
                : throw createFault(null);
    }
}
