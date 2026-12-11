using UltimateFlags.Abstraction.Exceptions.Reasons;

namespace UltimateFlags.Abstraction.Exceptions.ServerFaults;

public class FlagPurgeFailed : ServerFault
{
    public FlagPurgeFailed()
    {
    }

    public FlagPurgeFailed(string? message)
        : base(message)
    {
    }

    public FlagPurgeFailed(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    protected override ServerFaultReason Reason => ServerFaultReason.FlagPurgeFailed;
}
