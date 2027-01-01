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
        catch (OperationCanceledException)
        {
            // Whoever asked may have given up before the time was over: the program is closed then too, so it is never left running with nobody waiting for it.
            process.Kill(true);

            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
