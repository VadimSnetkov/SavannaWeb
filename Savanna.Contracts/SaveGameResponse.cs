namespace Savanna.Contracts;

/// Summary:
/// Confirms which exact revision was saved successfully.
public sealed record SaveGameResponse(SavedGameSummary Save, long Revision);
