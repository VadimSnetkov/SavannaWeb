namespace Savanna.Contracts;

/// Summary:
/// Identifies the running session to save under a user-supplied name.
public sealed record SaveGameRequest(Guid GameId, string Name);
