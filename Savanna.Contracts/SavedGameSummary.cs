namespace Savanna.Contracts;

/// Summary:
/// Describes a user's save without downloading the full animal state.
public sealed record SavedGameSummary(Guid Id, string Name, long Round,
    Dictionary<string, int> AnimalCounts, DateTimeOffset SavedAt);
