using System.Text.Json;
using Savanna.Contracts;
using Savanna.Core.Configuration;
using Savanna.Core.Models;
using Savanna.Core.Service;
using Savanna.Simulation.Api.Models;

namespace Savanna.Simulation.Api.Service;

public sealed class GameSessionService
{
    private readonly SimulationService _simulation;
    private readonly AnimalSpawnService _spawner;
    private readonly AnimalCatalog _catalog;
    private readonly SimulationOptions _options;
    private readonly PluginLoadResult _plugins;
    private string? _error;
    private readonly CheckpointService _checkpoints;
    public string OwnerId { get; set; } = "";
    public long Revision { get; private set; }

    public Guid Id { get; } = Guid.NewGuid();
    public bool IsRunning { get; private set; }
    public DateTimeOffset LastAccess { get; set; }

    /// Summary:
    /// Holds the engine and behavior instances belonging to one browser game.
    public GameSessionService(SimulationService simulation, AnimalSpawnService spawner,
        AnimalCatalog catalog, SimulationOptions options, PluginLoadResult plugins, CheckpointService checkpoints)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(spawner);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(plugins);
        ArgumentNullException.ThrowIfNull(checkpoints);
        _simulation = simulation;
        _spawner = spawner;
        _catalog = catalog;
        _options = options;
        _plugins = plugins;
        _checkpoints = checkpoints;
    }

    /// Summary:
    /// Copies the current state so responses cannot change during serialization.
    public GameResponse Snapshot()
    {
        var state = _simulation.State;
        var animals = state.Animals.Select(animal => new AnimalResponse(
            animal.Id, animal.Type, animal.Position.Row, animal.Position.Column,
            animal.Health, state.Round - animal.BirthRound, animal.OffspringCount,
            animal.Speed, animal.VisionRange)).ToArray();
        var species = _catalog.Animals.Select(entry => new SpeciesResponse(
            entry.Key, entry.Value.Symbol.ToString(), entry.Value.SpawnKey.ToString(),
            entry.Value.IsPredator, animals.Count(animal => animal.Species == entry.Key))).ToArray();
        var warnings = _plugins.Warnings.Concat(_catalog.Warnings).ToList();
        if (_error is not null) warnings.Add(_error);
        return new GameResponse(Id, state.Width, state.Height, state.Round, IsRunning,
            _options.RoundDelayMilliseconds, animals, species, warnings.Distinct().ToArray(), Revision);
    }

    /// Summary:
    /// Applies a command and returns a message for expected conflicts instead of throwing.
    public string? Execute(GameCommand command, string? species = null)
    {
        if (_error is not null && command is not GameCommand.Read and not GameCommand.Pause)
            return _error;

        switch (command)
        {
            case GameCommand.Read:
                break;
            case GameCommand.AddAnimal:
                ArgumentException.ThrowIfNullOrWhiteSpace(species);
                if (!_spawner.TryAddAnimal(_simulation.State, species)) return "The field is full.";
                Revision++;
                break;
            case GameCommand.Play:
                IsRunning = true;
                break;
            case GameCommand.Pause:
                IsRunning = false;
                break;
            case GameCommand.Step:
                if (IsRunning) return "Pause the game before stepping.";
                _simulation.AdvanceRound();
                Revision++;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }
        return null;
    }

    /// Summary:
    /// Gives a running game one round of simulation time.
    public void Tick()
    {
        if (IsRunning) { _simulation.AdvanceRound(); Revision++; }
    }

    /// Summary:
    /// Exports a paused and healthy game, including hidden birth tracking.
    public CheckpointResult Export()
    {
        if (IsRunning || _error is not null)
            return new CheckpointResult(GameResultStatus.Conflict, Message: "Pause a healthy game before saving.");
        var checkpoint = _checkpoints.Capture(_simulation.State);
        var counts = _catalog.Animals.Keys.ToDictionary(species => species,
            species => checkpoint.Animals.Count(a => a.Species == species));
        return new CheckpointResult(GameResultStatus.Success,
            new GameCheckpoint(Revision, checkpoint.Round, counts, JsonSerializer.SerializeToElement(checkpoint)));
    }

    /// Summary:
    /// Restores a validated snapshot into a new paused session.
    public string? Restore(GameCheckpoint checkpoint)
    {
        if (checkpoint.State.ValueKind != JsonValueKind.Object) return "The saved game has an invalid format.";
        try
        {
            var state = checkpoint.State.Deserialize<SimulationCheckpoint>();
            return state is null ? "The saved game is empty." : _checkpoints.Restore(_simulation.State, state);
        }
        catch (JsonException) { return "The saved game has an invalid format."; }
    }

    /// Summary:
    /// Stops a failed game without stopping other sessions.
    public void StopAfterError()
    {
        IsRunning = false;
        _error = "The simulation stopped after an error. Start a new game to continue.";
    }
}
