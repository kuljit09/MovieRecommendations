using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieRecommender.Infrastructure.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Movies",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Title = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                Genre = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Director = table.Column<string>(type: "TEXT", nullable: false),
                Cast = table.Column<string>(type: "TEXT", nullable: false),
                ReleaseYear = table.Column<int>(type: "INTEGER", nullable: false),
                ImdbRating = table.Column<double>(type: "REAL", nullable: false),
                Language = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "English"),
                PosterUrl = table.Column<string>(type: "TEXT", nullable: false),
                EmbeddingId = table.Column<string>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table => { table.PrimaryKey("PK_Movies", x => x.Id); });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table => { table.PrimaryKey("PK_Users", x => x.Id); });

        migrationBuilder.CreateTable(
            name: "WatchHistories",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                MovieId = table.Column<int>(type: "INTEGER", nullable: false),
                WatchedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UserRating = table.Column<int>(type: "INTEGER", nullable: false),
                Completed = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WatchHistories", x => x.Id);
                table.ForeignKey("FK_WatchHistories_Movies_MovieId", x => x.MovieId, "Movies", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_WatchHistories_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_Movies_Title", "Movies", "Title");
        migrationBuilder.CreateIndex("IX_Movies_EmbeddingId", "Movies", "EmbeddingId", unique: true,
            filter: "[EmbeddingId] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_Users_Email", "Users", "Email", unique: true);
        migrationBuilder.CreateIndex("IX_WatchHistories_UserId_MovieId", "WatchHistories", new[] { "UserId", "MovieId" });
        migrationBuilder.CreateIndex("IX_WatchHistories_MovieId", "WatchHistories", "MovieId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "WatchHistories");
        migrationBuilder.DropTable(name: "Movies");
        migrationBuilder.DropTable(name: "Users");
    }
}
