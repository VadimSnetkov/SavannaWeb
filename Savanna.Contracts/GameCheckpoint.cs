using System.Text.Json;
namespace Savanna.Contracts;

/// Summary:
/// Transfers an opaque engine snapshot and list-screen metadata between APIs.
public sealed record GameCheckpoint(long Revision, long Round, Dictionary<string, int> AnimalCounts, JsonElement State);
