using System.Net;
using System.Net.Sockets;
using System.Text;

namespace L4D2MatchStream.Tests.Fakes;

public sealed class FakeGameConsole : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public FakeGameConsole(params string[] answers)
    {
        listener.Start();

        var endpoint = (IPEndPoint)listener.LocalEndpoint;

        Port = endpoint.Port;
        _ = AnswerAsync(answers);
    }

    public int Port { get; }

    public void Dispose()
    {
        listener.Dispose();
    }

    // Each answer goes to one connection, in order: the program opens a new one at every check of the game.
    private async Task AnswerAsync(string[] answers)
    {
        foreach (var answer in answers)
        {
            using var client = await listener.AcceptTcpClientAsync();

            var stream = client.GetStream();
            var buffer = new byte[1024];

            await stream.ReadAtLeastAsync(buffer, 1);

            var bytes = Encoding.UTF8.GetBytes(answer);

            await stream.WriteAsync(bytes);
        }
    }
}
