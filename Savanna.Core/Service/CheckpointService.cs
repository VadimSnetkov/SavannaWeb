using System.Security.Cryptography;
using System.Text.Json;
using Savanna.Core.Configuration;
using Savanna.Core.Models;

namespace Savanna.Core.Service;

public sealed class CheckpointService
{
    public const int CurrentVersion = 1;
    private readonly AnimalCatalog _catalog;
    private readonly string _fingerprint;

    /// Summary:
    /// Captures the configured rules so incompatible saves are rejected explicitly.
    public CheckpointService(AnimalCatalog catalog, SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(options);
        _catalog = catalog;
        _fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            options.PredatorEatingHealthGain,
            Animals = catalog.Animals.OrderBy(entry => entry.Key).ToArray()
        })));
    }

    /// Summary:
    /// Copies animals and birth tracking without retaining mutable engine references.
    public SimulationCheckpoint Capture(SavannaState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new SimulationCheckpoint(CurrentVersion, _fingerprint, state.Width, state.Height, state.Round,
            state.Animals.Select(a => new AnimalCheckpoint(a.Id, a.Type, a.Position.Row, a.Position.Column,
                a.Health, a.BirthRound, a.OffspringCount, a.Speed, a.VisionRange, a.IsPredator)).ToArray(),
            state.NearbyRounds.Where(pair => state.Animals.Any(a => a.Id == pair.Key.First)
                && state.Animals.Any(a => a.Id == pair.Key.Second))
                .Select(pair => new BirthCheckpoint(pair.Key.First, pair.Key.Second, pair.Value)).ToArray());
    }

    /// Summary:
    /// Validates the complete save before replacing the destination state.
    public string? Restore(SavannaState state, SimulationCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(checkpoint);
        if (checkpoint.Version != CurrentVersion) return "This save uses an unsupported format.";
        if (checkpoint.Width != state.Width || checkpoint.Height != state.Height ||
            checkpoint.RulesFingerprint != _fingerprint)
            return "The saved game needs the same field settings, animal rules and installed species.";
        if (checkpoint.Round < 0 || checkpoint.Animals is null || checkpoint.Births is null ||
            checkpoint.Animals.Length > state.Width * state.Height)
            return "The saved game contains invalid state.";

        var animals = new List<Animal>();
        var ids = new HashSet<Guid>();
        var cells = new HashSet<(int, int)>();
        foreach (var a in checkpoint.Animals)
        {
            if (a is null || string.IsNullOrWhiteSpace(a.Species) || !_catalog.Animals.TryGetValue(a.Species, out var rules) ||
                a.Id == Guid.Empty || !ids.Add(a.Id) || !cells.Add((a.Row, a.Column)) ||
                a.Row < 0 || a.Row >= state.Height || a.Column < 0 || a.Column >= state.Width ||
                a.Health <= 0 || a.BirthRound < 0 || a.BirthRound > checkpoint.Round || a.OffspringCount < 0 ||
                a.Speed != rules.Speed || a.VisionRange != rules.VisionRange || a.IsPredator != rules.IsPredator)
                return "The saved game contains invalid animals or unavailable species.";
            animals.Add(new Animal(a.Species, a.Speed, a.VisionRange, new Position(a.Row, a.Column), a.Health, a.IsPredator)
            { Id = a.Id, BirthRound = a.BirthRound, OffspringCount = a.OffspringCount });
        }
        var indices = animals.Select((animal, index) => (animal.Id, index)).ToDictionary(x => x.Id, x => x.index);
        var births = new Dictionary<(Guid, Guid), int>();
        foreach (var pair in checkpoint.Births)
        {
            if (pair is null || !indices.TryGetValue(pair.First, out var first) ||
                !indices.TryGetValue(pair.Second, out var second) || first >= second ||
                pair.Rounds < 0 || pair.Rounds > BirthService.RequiredNearbyRounds || animals[first].Type != animals[second].Type ||
                MovementService.GetDistance(animals[first].Position, animals[second].Position) > BirthService.BirthDistance ||
                !births.TryAdd((pair.First, pair.Second), pair.Rounds))
                return "The saved game contains invalid birth tracking.";
        }
        state.MutableAnimals.Clear();
        state.MutableAnimals.AddRange(animals);
        state.NearbyRounds = births;
        state.Round = checkpoint.Round;
        return null;
    }
}
