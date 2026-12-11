using UltimateFlags.Abstraction.Exceptions.Reasons;

namespace UltimateFlags.Abstraction.Exceptions.ClientFaults;

public class ConcurrencyConflict : ClientFault
{
    public ConcurrencyConflict()
    {
    }

    public ConcurrencyConflict(string? message)
        : base(message)
    {
    }

    public ConcurrencyConflict(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    protected override ClientFaultReason Reason => ClientFaultReason.ConcurrencyConflict;
}
