using System.Net;

namespace Erp101.IntegrationTests.Files;

/// <summary>The document server for the Office tests: answers what the API's named HTTP client asks it for, and remembers the addresses.</summary>
public sealed class FakeDocServer : HttpMessageHandler
{
    private readonly Dictionary<string, byte[]> _files = [];
    private readonly List<Uri> _requests = [];

    public IReadOnlyList<Uri> Requests => _requests;

    public void Serve(string url, byte[] bytes) => _files[url] = bytes;

    public void Clear()
    {
        _files.Clear();
        _requests.Clear();
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _requests.Add(request.RequestUri!);
        return Task.FromResult(_files.TryGetValue(request.RequestUri!.ToString(), out var bytes)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
