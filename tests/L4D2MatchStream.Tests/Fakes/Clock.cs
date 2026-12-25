using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Fakes;

public static class Clock
{
    private const int Steps = 2000;

    public static readonly DateTimeOffset Start = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    public static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1);

    // The work under test runs on other threads: the fake clock moves a second at a time and the real one gives them room to run.
    public static async Task AdvanceUntilAsync(FakeTimeProvider time, Func<bool> isDone)
    {
        for (var step = 0; step < Steps && !isDone(); step++)
        {
            time.Advance(Second);

            await Task.Delay(Pause);
        }
    }
}
