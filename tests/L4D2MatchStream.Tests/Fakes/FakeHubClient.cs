using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeHubClient : IHubClient
{
    public ServerLive? Live { get; set; }

    public Task<ServerLive?> LiveAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Live);
    }
}
