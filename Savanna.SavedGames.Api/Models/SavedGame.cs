namespace Savanna.SavedGames.Api.Models;

public sealed class SavedGame
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = "";
    public string Name { get; set; } = "";
    public long Round { get; set; }
    public string AnimalCountsJson { get; set; } = "{}";
    public string CheckpointJson { get; set; } = "{}";
    public DateTimeOffset SavedAt { get; set; }
}
