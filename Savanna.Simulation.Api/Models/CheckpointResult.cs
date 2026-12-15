using Savanna.Contracts;
namespace Savanna.Simulation.Api.Models;

/// Summary:
/// Returns an expected export outcome without throwing for ordinary conflicts.
public sealed record CheckpointResult(GameResultStatus Status, GameCheckpoint? Checkpoint = null, string? Message = null);
