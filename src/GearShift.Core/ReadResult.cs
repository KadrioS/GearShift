namespace GearShift.Core;

public sealed class ReadResult
{
    internal ReadResult(ReadStatus status, SetStore store, int version = 0, string? error = null)
    {
        Status = status;
        Store = store;
        Version = version;
        Error = error;
    }

    public ReadStatus Status { get; }

    public SetStore Store { get; }

    public int Version { get; }

    public string? Error { get; }
}
