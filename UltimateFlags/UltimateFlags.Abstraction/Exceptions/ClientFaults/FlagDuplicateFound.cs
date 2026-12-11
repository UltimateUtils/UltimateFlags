using UltimateFlags.Abstraction.Exceptions.Reasons;

namespace UltimateFlags.Abstraction.Exceptions.ClientFaults;

public class FlagDuplicateFound : ClientFault
{
    public FlagDuplicateFound()
    {
    }

    public FlagDuplicateFound(string? message)
        : base(message)
    {
    }

    public FlagDuplicateFound(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    protected override ClientFaultReason Reason => ClientFaultReason.FlagDuplicateFound;
}
