using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FootyConnect.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameEntityTimestampsToUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "Users",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "Users",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "Teams",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "Teams",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "TeamMembers",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "TeamMembers",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "PlayerPositions",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "PlayerPositions",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "MatchRequests",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "MatchRequests",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "Matches",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "Matches",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedDateTime",
                table: "FootballPitches",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedDateTime",
                table: "FootballPitches",
                newName: "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "Users",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "Users",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "Teams",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "Teams",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "TeamMembers",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "TeamMembers",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "PlayerPositions",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "PlayerPositions",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "MatchRequests",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "MatchRequests",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "Matches",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "Matches",
                newName: "CreatedDateTime");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "FootballPitches",
                newName: "UpdatedDateTime");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "FootballPitches",
                newName: "CreatedDateTime");
        }
    }
}
