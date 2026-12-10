using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UltimateFlags.Utils;

namespace UltimateFlags.EF.Db;

/// <summary>
///     Invalidates the IsOn cache after a write, and once more when the write's transaction commits.
/// </summary>
/// <remarks>
///     The library shares the application's DbContext and therefore its transaction. A write inside an explicit
///     transaction clears the cache before the commit, so another request could read the still-committed old value and
///     cache it; clearing again on commit removes it. Only commits made through EF (<c>Database.CommitTransaction</c>,
///     <c>IDbContextTransaction.Commit</c>) are seen: a DbTransaction committed directly or a TransactionScope is not.
///     Added to the application's DbContext as an interceptor by the DI registration.
/// </remarks>
internal sealed class FlagCacheInvalidator : DbTransactionInterceptor
{
    private readonly FlagCache _flagCache;

    // The transaction of each context that wrote flags inside a transaction; weak, so a context that is disposed
    // without a commit or rollback event leaves nothing behind.
    private readonly ConditionalWeakTable<DbContext, StrongBox<Guid>> _pendingTransactionIds = new();

    public FlagCacheInvalidator(FlagCache flagCache)
    {
        _flagCache = flagCache;
    }

    public void Invalidate(DbContext context)
    {
        _flagCache.Invalidate();

        Guid? transactionId = context.Database.CurrentTransaction?.TransactionId;

        if (transactionId.HasValue)
            _pendingTransactionIds.AddOrUpdate(context, new StrongBox<Guid>(transactionId.Value));
    }

    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        _OnTransactionEnded(eventData, committed: true);
    }

    public override Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _OnTransactionEnded(eventData, committed: true);

        return Task.CompletedTask;
    }

    public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData)
    {
        _OnTransactionEnded(eventData, committed: false);
    }

    public override Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _OnTransactionEnded(eventData, committed: false);

        return Task.CompletedTask;
    }

    public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData)
    {
        _Forget(eventData.Context, eventData.TransactionId);
    }

    public override Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _Forget(eventData.Context, eventData.TransactionId);

        return Task.CompletedTask;
    }

    private void _OnTransactionEnded(TransactionEndEventData eventData, bool committed)
    {
        if (_Forget(eventData.Context, eventData.TransactionId) && committed)
            _flagCache.Invalidate();
    }

    // True when the transaction was one that wrote flags.
    private bool _Forget(DbContext? context, Guid transactionId)
    {
        if (context is null
            || !_pendingTransactionIds.TryGetValue(context, out StrongBox<Guid>? pendingTransactionId)
            || pendingTransactionId.Value != transactionId)
            return false;

        _pendingTransactionIds.Remove(context);

        return true;
    }
}
