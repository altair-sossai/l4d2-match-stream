using System.Net;
using System.Net.Sockets;
using System.Text;

namespace L4D2MatchStream.Tests.Fakes;

public sealed class FakeGameConsole : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public FakeGameConsole(string answer)
    {
        listener.Start();

        var endpoint = (IPEndPoint)listener.LocalEndpoint;

        Port = endpoint.Port;
        Answering = AnswerAsync(answer);
    }

    public int Port { get; }

    public Task Answering { get; }

    public void Dispose()
    {
        listener.Dispose();
    }

    private async Task AnswerAsync(string answer)
    {
        using var client = await listener.AcceptTcpClientAsync();

        var stream = client.GetStream();
        var buffer = new byte[1024];

        await stream.ReadAtLeastAsync(buffer, 1);

        var bytes = Encoding.UTF8.GetBytes(answer);

        await stream.WriteAsync(bytes);
    }
}
