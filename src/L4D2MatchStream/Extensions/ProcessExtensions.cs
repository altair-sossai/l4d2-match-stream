using System.Diagnostics;

namespace L4D2MatchStream.Extensions;

public static class ProcessExtensions
{
    public static async Task WaitForExitOrKillAsync(this Process process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        waiting.CancelAfter(timeout);

        try
        {
            await process.WaitForExitAsync(waiting.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(true);
        }
    }
}
