using UltimateFlags.Abstraction.Exceptions.Reasons;

namespace UltimateFlags.Abstraction.Exceptions.ServerFaults;

public class FlagUpdateFailed : ServerFault
{
    public FlagUpdateFailed()
    {
    }

    public FlagUpdateFailed(string? message)
        : base(message)
    {
    }

    public FlagUpdateFailed(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    protected override ServerFaultReason Reason => ServerFaultReason.FlagUpdateFailed;
}
