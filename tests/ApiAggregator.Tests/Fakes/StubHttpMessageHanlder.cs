using System.Net;
using System.Text;
namespace ApiAggregator.Tests.Fakes;
/// <summary>Replaces the network: returns whatever the test decides for each request.</summary>
public sealed class StubHttpMessageHandler(Func<HttpRequestMessage,
HttpResponseMessage> respond) : HttpMessageHandler
{
public List<Uri> Requests { get; } = [];
protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage
request, CancellationToken cancellationToken)
{
Requests.Add(request.RequestUri!);
return Task.FromResult(respond(request));
}
public static HttpResponseMessage Json(string json, HttpStatusCode status
= HttpStatusCode.OK) =>

new(status) { Content = new StringContent(json, Encoding.UTF8,

"application/json") };
}