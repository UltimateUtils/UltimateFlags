namespace UltimateFlags.Configuration.Utils;

/// <summary>
///     The configuration backend reads flags from memory,
///     so its async methods run the sync ones and return a completed task.
///     An exception from the sync method is returned
///     as a faulted task rather than thrown at the call,
///     and an already cancelled token gives a cancelled task,
///     as a truly asynchronous implementation would.
/// </summary>
internal static class CompletedTasks
{
    public static Task<T> From<T>(Func<T> read, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<T>(cancellationToken);

        try
        {
            return Task.FromResult(read());
        }
        catch (Exception e)
        {
            return Task.FromException<T>(e);
        }
    }
}
