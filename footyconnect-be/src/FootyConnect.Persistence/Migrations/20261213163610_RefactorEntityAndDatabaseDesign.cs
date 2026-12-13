using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FootyConnect.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RefactorEntityAndDatabaseDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MatchRequests_FootballPitches_FootballPitchId",
                table: "MatchRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_MatchRequests_TimeSlots_TimeSlotId",
                table: "MatchRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Teams_Users_CaptainId",
                table: "Teams");

            // The old match-request model points at a published time slot and a pitch and
            // carries no opponent team, so it cannot be reshaped in place. The table has no
            // shipped data; recreate it from scratch.
            migrationBuilder.DropTable(
                name: "MatchRequests");

            migrationBuilder.DropTable(
                name: "TimeSlots");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TeamMembers",
                table: "TeamMembers");

            migrationBuilder.DropIndex(
                name: "IX_TeamMembers_TeamId",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "MemberRole",
                table: "TeamMembers");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "TeamMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("UPDATE [TeamMembers] SET [Id] = NEWID() WHERE [Id] IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "TeamMembers",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDateTime",
                table: "TeamMembers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "TeamMembers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "JoinedAtUtc",
                table: "TeamMembers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<DateTime>(
                name: "LeftAtUtc",
                table: "TeamMembers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedDateTime",
                table: "TeamMembers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MemberRole",
                table: "TeamMembers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Player");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TeamMembers",
                table: "TeamMembers",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_TeamId_UserId",
                table: "TeamMembers",
                columns: new[] { "TeamId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_UserId",
                table: "TeamMembers",
                column: "UserId");

            migrationBuilder.RenameColumn(
                name: "CaptainId",
                table: "Teams",
                newName: "ManagerId");

            migrationBuilder.RenameIndex(
                name: "IX_Teams_CaptainId",
                table: "Teams",
                newName: "IX_Teams_ManagerId");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Teams",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "MatchFormat",
                table: "Teams",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "FiveASide");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Teams",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<string>(
                name: "SkillLevel",
                table: "Teams",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Beginner");

            migrationBuilder.CreateTable(
                name: "PlayerPositions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PositionGroup = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerPositions", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "PlayerPositions",
                columns: new[] { "Id", "Code", "CreatedDateTime", "Name", "PositionGroup", "SortOrder", "UpdatedDateTime" },
                values: new object[,]
                {
                    { 1, "GK", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Goalkeeper", "Goalkeeper", 1, null },
                    { 2, "CB", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Centre Back", "Defender", 2, null },
                    { 3, "LB", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Left Back", "Defender", 3, null },
                    { 4, "RB", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Right Back", "Defender", 4, null },
                    { 5, "CDM", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Defensive Midfielder", "Midfielder", 5, null },
                    { 6, "CM", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Central Midfielder", "Midfielder", 6, null },
                    { 7, "CAM", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Attacking Midfielder", "Midfielder", 7, null },
                    { 8, "LW", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Left Wing", "Forward", 8, null },
                    { 9, "RW", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Right Wing", "Forward", 9, null },
                    { 10, "ST", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Striker", "Forward", 10, null }
                });

            migrationBuilder.CreateTable(
                name: "MatchRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestingTeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpponentTeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProposedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProposedEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MatchFormat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RespondedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RespondedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchRequests", x => x.Id);
                    table.CheckConstraint("CK_MatchRequests_DifferentTeams", "[RequestingTeamId] <> [OpponentTeamId]");
                    table.CheckConstraint("CK_MatchRequests_ValidWindow", "[ProposedEndUtc] > [ProposedStartUtc]");
                    table.ForeignKey(
                        name: "FK_MatchRequests_Teams_OpponentTeamId",
                        column: x => x.OpponentTeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchRequests_Teams_RequestingTeamId",
                        column: x => x.RequestingTeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Matches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MatchRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamAId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamBId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MatchFormat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matches", x => x.Id);
                    table.CheckConstraint("CK_Matches_DifferentTeams", "[TeamAId] <> [TeamBId]");
                    table.CheckConstraint("CK_Matches_ValidWindow", "[EndUtc] > [StartUtc]");
                    table.ForeignKey(
                        name: "FK_Matches_MatchRequests_MatchRequestId",
                        column: x => x.MatchRequestId,
                        principalTable: "MatchRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matches_Teams_TeamAId",
                        column: x => x.TeamAId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matches_Teams_TeamBId",
                        column: x => x.TeamBId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_OpponentTeamId_ProposedStartUtc_ProposedEndUtc",
                table: "MatchRequests",
                columns: new[] { "OpponentTeamId", "ProposedStartUtc", "ProposedEndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_RequestingTeamId_OpponentTeamId_ProposedStartUtc",
                table: "MatchRequests",
                columns: new[] { "RequestingTeamId", "OpponentTeamId", "ProposedStartUtc" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_RequestingTeamId_ProposedStartUtc_ProposedEndUtc",
                table: "MatchRequests",
                columns: new[] { "RequestingTeamId", "ProposedStartUtc", "ProposedEndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_MatchRequestId",
                table: "Matches",
                column: "MatchRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Matches_TeamAId_StartUtc_EndUtc",
                table: "Matches",
                columns: new[] { "TeamAId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_TeamBId_StartUtc_EndUtc",
                table: "Matches",
                columns: new[] { "TeamBId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerPositions_Code",
                table: "PlayerPositions",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Teams_Users_ManagerId",
                table: "Teams",
                column: "ManagerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Teams_Users_ManagerId",
                table: "Teams");

            migrationBuilder.DropTable(
                name: "Matches");

            migrationBuilder.DropTable(
                name: "MatchRequests");

            migrationBuilder.DropTable(
                name: "PlayerPositions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TeamMembers",
                table: "TeamMembers");

            migrationBuilder.DropIndex(
                name: "IX_TeamMembers_TeamId_UserId",
                table: "TeamMembers");

            migrationBuilder.DropIndex(
                name: "IX_TeamMembers_UserId",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "CreatedDateTime",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "JoinedAtUtc",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "LeftAtUtc",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "MemberRole",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "UpdatedDateTime",
                table: "TeamMembers");

            migrationBuilder.AddColumn<int>(
                name: "MemberRole",
                table: "TeamMembers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_TeamMembers",
                table: "TeamMembers",
                columns: new[] { "UserId", "TeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_TeamId",
                table: "TeamMembers",
                column: "TeamId");

            migrationBuilder.DropColumn(
                name: "MatchFormat",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "SkillLevel",
                table: "Teams");

            migrationBuilder.RenameColumn(
                name: "ManagerId",
                table: "Teams",
                newName: "CaptainId");

            migrationBuilder.RenameIndex(
                name: "IX_Teams_ManagerId",
                table: "Teams",
                newName: "IX_Teams_CaptainId");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Teams",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.CreateTable(
                name: "TimeSlots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimeSlots_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MatchRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FootballPitchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestingTeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TimeSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MatchRequests_FootballPitches_FootballPitchId",
                        column: x => x.FootballPitchId,
                        principalTable: "FootballPitches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchRequests_Teams_RequestingTeamId",
                        column: x => x.RequestingTeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchRequests_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_FootballPitchId",
                table: "MatchRequests",
                column: "FootballPitchId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_RequestingTeamId",
                table: "MatchRequests",
                column: "RequestingTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRequests_TimeSlotId",
                table: "MatchRequests",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_TimeSlots_TeamId",
                table: "TimeSlots",
                column: "TeamId");

            migrationBuilder.AddForeignKey(
                name: "FK_Teams_Users_CaptainId",
                table: "Teams",
                column: "CaptainId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
