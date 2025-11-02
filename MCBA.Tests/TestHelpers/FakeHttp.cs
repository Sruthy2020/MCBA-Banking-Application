using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

//simple delegate-based http handler used by tests...
public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _impl;

    public FakeHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> impl)
        => _impl = impl ?? throw new ArgumentNullException(nameof(impl)); //must supply delegate...

    //route SendAsync into our injected delegate...
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => _impl(request, cancellationToken);
}
