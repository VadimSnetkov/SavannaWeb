using System.Net.Http.Headers;
using Savanna.Contracts;

namespace Savanna.SavedGames.Api.Service;

public sealed class SimulationClient
{
    private readonly HttpClient _client;

    /// Summary:
    /// Receives the configured simulation API connection.
    public SimulationClient(HttpClient client) => _client = client;

    /// Summary:
    /// Forwards the caller's token so simulation independently checks ownership.
    public async Task<HttpResponseMessage> Send(string authorization, HttpMethod method, string path,
        GameCheckpoint? checkpoint, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorization);
        if (checkpoint is not null) request.Content = JsonContent.Create(checkpoint);
        return await _client.SendAsync(request, cancellationToken);
    }
}
