using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace TechZone.Tests.Support;

internal sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

    public RecordingHttpMessageHandler(HttpStatusCode statusCode, string content)
        : this((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        }))
    {
    }

    public RecordingHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    {
        _handler = handler;
    }

    public int CallCount { get; private set; }

    public Uri? RequestUri { get; private set; }

    public string? RequestBody { get; private set; }

    public AuthenticationHeaderValue? Authorization { get; private set; }

    public string? ContentType { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CallCount++;
        RequestUri = request.RequestUri;
        Authorization = request.Headers.Authorization;
        ContentType = request.Content?.Headers.ContentType?.MediaType;
        RequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return await _handler(request, cancellationToken);
    }
}
