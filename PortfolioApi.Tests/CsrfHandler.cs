using System.Net.Http.Json;
using System.Text.Json;

namespace PortfolioApi.Tests;

// Doet in de tests wat client.js in React doet: vóór iedere schrijfactie
// een CSRF-token ophalen en dat meesturen in de header X-CSRF-TOKEN.
public sealed class CsrfHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
        {
            using var csrfRequest = new HttpRequestMessage(
                HttpMethod.Get,
                new Uri(request.RequestUri!, "/api/security/csrf"));
            using var csrfResponse = await base.SendAsync(csrfRequest, cancellationToken);
            var body = await csrfResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            request.Headers.Add("X-CSRF-TOKEN", body.GetProperty("token").GetString());
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
