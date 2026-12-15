using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Savanna.SavedGames.Api.Migrations
{
    /// Summary:
        /// Defines the generated database schema for this migration.
    public partial class InitialSavedGames : Migration
    {
        /// Summary:
        /// Defines the generated database schema for this migration.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SavedGames",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Round = table.Column<long>(type: "bigint", nullable: false),
                    AnimalCountsJson = table.Column<string>(type: "jsonb", nullable: false),
                    CheckpointJson = table.Column<string>(type: "jsonb", nullable: false),
                    SavedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedGames", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SavedGames_OwnerId_SavedAt",
                table: "SavedGames",
                columns: new[] { "OwnerId", "SavedAt" });
        }

        /// Summary:
        /// Defines the generated database schema for this migration.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SavedGames");
        }
    }
}
