using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Savanna.Contracts;
using Savanna.SavedGames.Api.Models;
using Savanna.SavedGames.Api.Persistence;

namespace Savanna.SavedGames.Api.Service;

public sealed class SavedGameService
{
    private readonly SavedGamesDbContext _database;
    private readonly TimeProvider _clock;

    /// Summary:
    /// Receives the service's own persistence context and clock.
    public SavedGameService(SavedGamesDbContext database, TimeProvider clock)
    { ArgumentNullException.ThrowIfNull(database); ArgumentNullException.ThrowIfNull(clock); _database = database; _clock = clock; }

    /// Summary:
    /// Lists only the caller's save metadata, excluding large snapshots.
    public async Task<SavedGameSummary[]> List(string ownerId, CancellationToken cancellationToken)
    {
        var games = await _database.SavedGames.AsNoTracking().Where(x => x.OwnerId == ownerId)
            .OrderByDescending(x => x.SavedAt)
            .Select(x => new { x.Id, x.Name, x.Round, x.AnimalCountsJson, x.SavedAt }).ToArrayAsync(cancellationToken);
        return games.Select(x => new SavedGameSummary(x.Id, x.Name, x.Round,
            JsonSerializer.Deserialize<Dictionary<string, int>>(x.AnimalCountsJson)!, x.SavedAt)).ToArray();
    }

    /// Summary:
    /// Writes a new named snapshot atomically after the simulation API confirms ownership.
    public async Task<SaveGameResponse> Save(string ownerId, string name, GameCheckpoint checkpoint, CancellationToken cancellationToken)
    {
        var game = new SavedGame
        {
            Id = Guid.NewGuid(), OwnerId = ownerId, Name = name.Trim(), Round = checkpoint.Round,
            AnimalCountsJson = JsonSerializer.Serialize(checkpoint.AnimalCounts),
            CheckpointJson = JsonSerializer.Serialize(checkpoint), SavedAt = _clock.GetUtcNow()
        };
        _database.SavedGames.Add(game);
        await _database.SaveChangesAsync(cancellationToken);
        return new SaveGameResponse(new SavedGameSummary(game.Id, game.Name, game.Round, checkpoint.AnimalCounts, game.SavedAt), checkpoint.Revision);
    }

    /// Summary:
    /// Reads an owned snapshot; missing and other users' IDs both return no result.
    public async Task<GameCheckpoint?> Read(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var json = await _database.SavedGames.AsNoTracking().Where(x => x.Id == id && x.OwnerId == ownerId)
            .Select(x => x.CheckpointJson).SingleOrDefaultAsync(cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<GameCheckpoint>(json);
    }

    /// Summary:
    /// Deletes only a snapshot belonging to the caller.
    public Task<int> Delete(string ownerId, Guid id, CancellationToken cancellationToken) =>
        _database.SavedGames.Where(x => x.Id == id && x.OwnerId == ownerId).ExecuteDeleteAsync(cancellationToken);
}
