using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Savanna.Contracts;
using Savanna.Simulation.Api.Models;
using Savanna.Tests.Helpers;

namespace Savanna.Tests;

[Collection("Simulation API")]
public sealed class AuthorizationTests
{
    /// Summary:
    /// Rejects requests without authentication before creating an in-memory game.
    [Fact]
    public async Task AnonymousRequests_RequireAuthentication()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/games", null)).StatusCode);
    }

    /// Summary:
    /// Checks signature, expiration, issuer and audience through the actual API middleware.
    [Theory]
    [InlineData("signature")]
    [InlineData("expiration")]
    [InlineData("issuer")]
    [InlineData("audience")]
    public async Task InvalidTokens_AreRejected(string invalid)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = TestTokens.Create(issuer: invalid == "issuer" ? "other" : "Savanna.Auth",
            audience: invalid == "audience" ? "other" : "Savanna",
            key: invalid == "signature" ? TestTokens.SigningKey + "other" : TestTokens.SigningKey,
            expired: invalid == "expiration");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/games", null)).StatusCode);
    }

    /// Summary:
    /// Rejects an authenticated token without a valid player identifier.
    [Fact]
    public async Task InvalidOwner_IsForbidden()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(owner: "invalid"));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/games", null)).StatusCode);
    }

    /// Summary:
    /// Prevents another account from reading, commanding, exporting or deleting an owned session.
    [Fact]
    public async Task OtherPlayer_CannotAccessGame()
    {
        using var factory = new ApiFactory();
        using var owner = factory.CreateClient();
        var game = (await (await owner.PostAsync("/api/games", null)).Content.ReadFromJsonAsync<GameResponse>())!;
        using var other = factory.CreateClient();
        other.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(Guid.NewGuid().ToString()));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/games/{game.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/games/{game.Id}/step", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/games/{game.Id}/checkpoint")).StatusCode);
        await other.DeleteAsync($"/api/games/{game.Id}");
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/games/{game.Id}")).StatusCode);
    }

    /// Summary:
    /// Treats missing checkpoint state as an expected invalid save, without a server exception.
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"state\":null}")]
    public async Task MissingCheckpointState_IsRejected(string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync("/api/games/import", content)).StatusCode);
    }

    /// Summary:
    /// Exports a stable paused revision and restores all visible animal statistics, including plugin animals.
    [Fact]
    public async Task Checkpoint_RestoresPausedGameWithStableAnimalIdentity()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var created = (await (await client.PostAsync("/api/games", null)).Content.ReadFromJsonAsync<GameResponse>())!;
        await client.PostAsJsonAsync($"/api/games/{created.Id}/animals", new { species = "Zebra" });
        var before = (await (await client.PostAsync($"/api/games/{created.Id}/step", null)).Content.ReadFromJsonAsync<GameResponse>())!;
        var checkpoint = await client.GetFromJsonAsync<GameCheckpoint>($"/api/games/{created.Id}/checkpoint");
        Assert.Equal(before.Revision, checkpoint!.Revision);
        var loaded = (await (await client.PostAsJsonAsync("/api/games/import", checkpoint)).Content.ReadFromJsonAsync<GameResponse>())!;
        Assert.NotEqual(before.Id, loaded.Id);
        Assert.False(loaded.IsRunning);
        Assert.Equal(before.Round, loaded.Round);
        Assert.Equal(before.Animals, loaded.Animals);
        await client.PostAsync($"/api/games/{created.Id}/play", null);
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"/api/games/{created.Id}/checkpoint")).StatusCode);
    }
}
