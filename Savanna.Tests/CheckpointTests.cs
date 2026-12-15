using Microsoft.Extensions.Configuration;
using Savanna.Core.Configuration;
using Savanna.Core.Models;
using Savanna.Core.Service;
using Savanna.Core.Validator;
using Savanna.Tests.Helpers;

namespace Savanna.Tests;

public sealed class CheckpointTests
{
    /// Summary:
    /// Preserves the first two nearby rounds so birth occurs on the next loaded round.
    [Fact]
    public void Restore_PreservesBirthProgressAndOffspringCounts()
    {
        var (simulation, spawner, checkpoints) = CreateEngine();
        spawner.TryAddAnimalAt(simulation.State, "Antelope", new Position(0, 0));
        spawner.TryAddAnimalAt(simulation.State, "Antelope", new Position(0, 1));
        simulation.AdvanceRound(); simulation.AdvanceRound();
        var snapshot = checkpoints.Capture(simulation.State);
        Assert.Equal(2, Assert.Single(snapshot.Births).Rounds);
        var (loaded, _, loader) = CreateEngine();
        Assert.Null(loader.Restore(loaded.State, snapshot));
        Assert.Equal(snapshot.Animals.Select(a => a.Id), loaded.State.Animals.Select(a => a.Id));
        loaded.AdvanceRound();
        Assert.Equal(3, loaded.State.Animals.Count);
        Assert.All(loaded.State.Animals.Take(2), parent => Assert.Equal(1, parent.OffspringCount));
        var afterBirth = loader.Capture(loaded.State);
        var (again, _, againLoader) = CreateEngine();
        Assert.Null(againLoader.Restore(again.State, afterBirth));
        Assert.Equal(afterBirth.Animals, againLoader.Capture(again.State).Animals);
        Assert.Equal(afterBirth.Births, againLoader.Capture(again.State).Births);
    }

    /// Summary:
    /// Rejects corrupt or incompatible state without partially replacing the current game.
    [Theory]
    [InlineData("version")]
    [InlineData("rules")]
    [InlineData("species")]
    [InlineData("duplicate")]
    [InlineData("health")]
    [InlineData("position")]
    [InlineData("birth")]
    public void Restore_RejectsInvalidSnapshotsAtomically(string invalid)
    {
        var (simulation, spawner, checkpoints) = CreateEngine();
        spawner.TryAddAnimalAt(simulation.State, "Antelope", new Position(0, 0));
        var before = checkpoints.Capture(simulation.State);
        var animal = before.Animals[0];
        var damaged = invalid switch
        {
            "version" => before with { Version = 99 },
            "rules" => before with { RulesFingerprint = "different" },
            "species" => before with { Animals = [animal with { Species = "MissingPlugin" }] },
            "duplicate" => before with { Animals = [animal, animal] },
            "health" => before with { Animals = [animal with { Health = 0 }] },
            "position" => before with { Animals = [animal with { Row = -1 }] },
            _ => before with { Births = [new BirthCheckpoint(animal.Id, Guid.NewGuid(), 2)] }
        };
        Assert.NotNull(checkpoints.Restore(simulation.State, damaged));
        Assert.Equal(before.Animals, checkpoints.Capture(simulation.State).Animals);
        Assert.Equal(before.Round, simulation.State.Round);
    }

    /// Summary:
    /// Creates a real engine with stationary animals to make births deterministic.
    private static (SimulationService, AnimalSpawnService, CheckpointService) CreateEngine()
    {
        var config = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("api-appsettings.json").Build();
        var options = config.GetSection("Simulation").Get<SimulationOptions>()!;
        var catalog = new AnimalCatalog(options, [new TestAnimalBehavior("Antelope"), new TestAnimalBehavior("Lion")]);
        var random = new Random(42);
        var spawner = new AnimalSpawnService(catalog, random);
        var health = new HealthService(options);
        var simulation = new SimulationService(options, new SimulationOptionsValidator(),
            new AnimalMovementService(catalog, health), random, health, new BirthService(spawner, random));
        return (simulation, spawner, new CheckpointService(catalog, options));
    }
}
