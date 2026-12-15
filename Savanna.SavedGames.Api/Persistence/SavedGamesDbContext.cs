using Microsoft.EntityFrameworkCore;
using Savanna.SavedGames.Api.Models;

namespace Savanna.SavedGames.Api.Persistence;

public sealed class SavedGamesDbContext : DbContext
{
    public DbSet<SavedGame> SavedGames => Set<SavedGame>();

    /// Summary:
    /// Connects only to the saved-games database.
    public SavedGamesDbContext(DbContextOptions<SavedGamesDbContext> options) : base(options) { }

    /// Summary:
    /// Maps metadata and JSON snapshots and indexes each owner's save list.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var game = modelBuilder.Entity<SavedGame>();
        game.HasKey(x => x.Id);
        game.Property(x => x.OwnerId).HasMaxLength(36).IsRequired();
        game.Property(x => x.Name).HasMaxLength(80).IsRequired();
        game.Property(x => x.AnimalCountsJson).HasColumnType("jsonb").IsRequired();
        game.Property(x => x.CheckpointJson).HasColumnType("jsonb").IsRequired();
        game.HasIndex(x => new { x.OwnerId, x.SavedAt });
    }
}
