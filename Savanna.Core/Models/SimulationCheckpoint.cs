namespace Savanna.Core.Models;

/// Summary:
/// Represents a versioned save, independent of HTTP and database storage.
public sealed record SimulationCheckpoint(int Version, string RulesFingerprint, int Width,
    int Height, long Round, AnimalCheckpoint[] Animals, BirthCheckpoint[] Births);
