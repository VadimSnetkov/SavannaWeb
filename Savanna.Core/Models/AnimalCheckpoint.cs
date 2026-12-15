namespace Savanna.Core.Models;

/// Summary:
/// Stores all persistent state of one living animal.
public sealed record AnimalCheckpoint(Guid Id, string Species, int Row, int Column,
    decimal Health, long BirthRound, int OffspringCount, int Speed, int VisionRange, bool IsPredator);
