namespace Savanna.Core.Models;

/// Summary:
/// Preserves a pair's consecutive nearby rounds across save and load.
public sealed record BirthCheckpoint(Guid First, Guid Second, int Rounds);
