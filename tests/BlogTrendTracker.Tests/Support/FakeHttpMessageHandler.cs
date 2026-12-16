using System.Net;
using System.Text;

namespace BlogTrendTracker.Tests.Support;

/// <summary>테스트용 HttpMessageHandler. 요청마다 지정한 응답을 돌려주고 호출 횟수를 기록한다.</summary>
public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    public int RequestCount { get; private set; }

    public List<Uri> RequestedUris { get; } = new();

    public static FakeHttpMessageHandler FromXml(string xml)
    {
        return new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(xml, Encoding.UTF8, "application/xml")
        });
    }

    public static FakeHttpMessageHandler FromStatus(HttpStatusCode statusCode)
    {
        return new FakeHttpMessageHandler(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent("error", Encoding.UTF8, "text/plain")
        });
    }

    public static FakeHttpMessageHandler Throwing(Exception exception)
    {
        return new FakeHttpMessageHandler(_ => throw exception);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        if (request.RequestUri != null) RequestedUris.Add(request.RequestUri);
        return Task.FromResult(_responder(request));
    }
}
