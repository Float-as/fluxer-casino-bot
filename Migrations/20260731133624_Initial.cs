using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CasinoBot.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RouletteBets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    GameId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    BetType = table.Column<int>(type: "INTEGER", nullable: false),
                    Number = table.Column<uint>(type: "INTEGER", nullable: true),
                    Amount = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouletteBets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RouletteGames",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MessageId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", maxLength: 256, nullable: false),
                    WinningNumber = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouletteGames", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<ulong>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserName = table.Column<string>(type: "TEXT", nullable: false),
                    WheelSpinsCount = table.Column<ulong>(type: "INTEGER", nullable: false),
                    BlackjackRounds = table.Column<ulong>(type: "INTEGER", nullable: false),
                    BlackjackRoundsWon = table.Column<ulong>(type: "INTEGER", nullable: false),
                    BlackjackWinnings = table.Column<decimal>(type: "TEXT", nullable: false),
                    RouletteRounds = table.Column<ulong>(type: "INTEGER", nullable: false),
                    RouletteWon = table.Column<ulong>(type: "INTEGER", nullable: false),
                    RouletteWinnings = table.Column<decimal>(type: "TEXT", nullable: false),
                    Balance = table.Column<decimal>(type: "TEXT", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastUpdate = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RouletteBets_Id",
                table: "RouletteBets",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RouletteGames_Id",
                table: "RouletteGames",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserId",
                table: "Users",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RouletteBets");

            migrationBuilder.DropTable(
                name: "RouletteGames");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
