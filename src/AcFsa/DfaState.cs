namespace AcFsa;

using System.Collections.Concurrent;

internal sealed class DfaState
{
    public bool IsEnd { get; set; }
    public int WordId { get; set; }
    public int WordLength { get; set; }
    public ConcurrentDictionary<char, DfaState> Children { get; } = new();
    public DfaState? Fail { get; set; }
    public DfaState Root { get; set; } = null!;
}