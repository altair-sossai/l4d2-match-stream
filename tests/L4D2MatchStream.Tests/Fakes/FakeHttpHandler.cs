using System.Net;
using System.Text;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeHttpHandler : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> answers = new();

    public List<SentRequest> Requests { get; } = [];

    public bool TimesOut { get; set; }

    public void Answer(HttpStatusCode status, string json)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        answers.Enqueue(response);
    }

    public void Answer(HttpStatusCode status, byte[] content)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new ByteArrayContent(content)
        };

        answers.Enqueue(response);
    }

    public void Answer(HttpStatusCode status, Stream content)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new StreamContent(content)
        };

        answers.Enqueue(response);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);

        // The key of the site is not a scheme and a value, so the header is read as it was written.
        var hasAuthorization = request.Headers.NonValidated.TryGetValues(AppConsts.KeyHeader, out var authorization);

        var sent = new SentRequest
        {
            Method = request.Method,
            Url = request.RequestUri!.ToString(),
            Authorization = hasAuthorization ? authorization.ToString() : null,
            Body = body
        };

        Requests.Add(sent);

        if (TimesOut)
            throw new TaskCanceledException("The request was canceled due to the configured timeout.");

        if (answers.Count == 0)
            throw new HttpRequestException("No connection.");

        return answers.Dequeue();
    }
}
