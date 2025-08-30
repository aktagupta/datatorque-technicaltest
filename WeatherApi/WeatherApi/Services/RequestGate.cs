using System.Threading;

namespace WeatherApi.Services;

/// <summary>
/// Returns true on every 5th call. Per-process, thread-safe.
/// In tests we can replace this with a deterministic fake.
/// </summary>
public interface IRequestGate
{
    bool IsFifth();   // true -> fail this request with 503
}

public sealed class FifthRequestGate : IRequestGate
{
    private int _counter = 0;
    public bool IsFifth()
        => Interlocked.Increment(ref _counter) % 5 == 0;
}
