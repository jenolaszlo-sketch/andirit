namespace Andirit.Gremlin;

/// <summary>
/// Raised before any mutation when the injected provider does not truthfully advertise the
/// atomic mutation capabilities the store requires. The store never degrades to partial or
/// non-atomic writes.
/// </summary>
public sealed class GraphStoreCapabilityException : InvalidOperationException
{
    public GraphStoreCapabilityException(string capability, string message)
        : base(message)
    {
        Capability = capability;
    }

    /// <summary>The capability or contract name that was missing.</summary>
    public string Capability { get; }
}
