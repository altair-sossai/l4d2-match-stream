using System.Diagnostics;
using L4D2MatchStream.Extensions;

namespace L4D2MatchStream.Tests.Extensions;

[TestClass]
public class ProcessExtensionsTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(200);

    [TestMethod]
    public async Task AProgramThatClosesInTimeIsLeftToClose()
    {
        using var process = Start();

        await process.StandardInput.WriteLineAsync("x");

        process.StandardInput.Close();

        await process.WaitForExitOrKillAsync(Long, CancellationToken.None);

        Assert.AreEqual(0, process.ExitCode);
    }

    [TestMethod]
    public async Task AProgramThatTakesTooLongIsClosed()
    {
        using var process = Start();
        using var limit = new CancellationTokenSource(Long);

        await process.WaitForExitOrKillAsync(Short, CancellationToken.None);
        await process.WaitForExitAsync(limit.Token);

        Assert.AreNotEqual(0, process.ExitCode);
    }

    [TestMethod]
    public async Task AProgramIsClosedWhenWhoeverWaitsForItGivesUp()
    {
        using var process = Start();
        using var limit = new CancellationTokenSource(Long);
        using var givingUp = new CancellationTokenSource(Short);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => process.WaitForExitOrKillAsync(Long, givingUp.Token));
        await process.WaitForExitAsync(limit.Token);

        Assert.AreNotEqual(0, process.ExitCode);
    }

    // Stands for ffmpeg: it goes on until what it is given ends, and closes well when it was given something.
    private static Process Start()
    {
        var start = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "findstr" : "cat",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };

        if (OperatingSystem.IsWindows())
            start.ArgumentList.Add("x");

        return Process.Start(start) ?? throw new InvalidOperationException("The program could not be started.");
    }
}
