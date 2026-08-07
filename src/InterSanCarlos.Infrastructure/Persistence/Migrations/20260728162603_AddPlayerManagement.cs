using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterSanCarlos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Football");

            migrationBuilder.CreateTable(
                name: "Positions",
                schema: "Football",
                columns: table => new
                {
                    PositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Abbreviation = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DisplayOrder = table.Column<short>(type: "smallint", nullable: false),
                    IsGoalkeeper = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Positions", x => x.PositionId);
                });

            migrationBuilder.CreateTable(
                name: "Players",
                schema: "Football",
                columns: table => new
                {
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrimaryPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SecondaryPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DominantFoot = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    JoinedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PublicName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Players", x => x.PlayerId);
                    table.CheckConstraint("CK_Players_DifferentPositions", "[PrimaryPositionId] IS NULL OR [SecondaryPositionId] IS NULL OR [PrimaryPositionId] <> [SecondaryPositionId]");
                    table.ForeignKey(
                        name: "FK_Players_People_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "Person",
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Players_Positions_PrimaryPositionId",
                        column: x => x.PrimaryPositionId,
                        principalSchema: "Football",
                        principalTable: "Positions",
                        principalColumn: "PositionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Players_Positions_SecondaryPositionId",
                        column: x => x.SecondaryPositionId,
                        principalSchema: "Football",
                        principalTable: "Positions",
                        principalColumn: "PositionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianPlayerLinks",
                schema: "Person",
                columns: table => new
                {
                    GuardianPlayerLinkId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    GuardianPersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipType = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CanViewProfile = table.Column<bool>(type: "bit", nullable: false),
                    CanViewAttendance = table.Column<bool>(type: "bit", nullable: false),
                    CanViewEvaluations = table.Column<bool>(type: "bit", nullable: false),
                    CanViewMedicalSummary = table.Column<bool>(type: "bit", nullable: false),
                    CanReceiveCommunications = table.Column<bool>(type: "bit", nullable: false),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianPlayerLinks", x => x.GuardianPlayerLinkId);
                    table.CheckConstraint("CK_GuardianPlayerLinks_ValidRange", "[ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_GuardianPlayerLinks_People_GuardianPersonId",
                        column: x => x.GuardianPersonId,
                        principalSchema: "Person",
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuardianPlayerLinks_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalSchema: "Football",
                        principalTable: "Players",
                        principalColumn: "PlayerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlayerPrivacyConsents",
                schema: "Person",
                columns: table => new
                {
                    PlayerPrivacyConsentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsentType = table.Column<byte>(type: "tinyint", nullable: false),
                    GrantedByPersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EvidenceDocumentUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerPrivacyConsents", x => x.PlayerPrivacyConsentId);
                    table.CheckConstraint("CK_PlayerPrivacyConsents_Validity", "([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] >= [GrantedAtUtc]) AND ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [GrantedAtUtc])");
                    table.ForeignKey(
                        name: "FK_PlayerPrivacyConsents_People_GrantedByPersonId",
                        column: x => x.GrantedByPersonId,
                        principalSchema: "Person",
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerPrivacyConsents_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalSchema: "Football",
                        principalTable: "Players",
                        principalColumn: "PlayerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlayerTeamMemberships",
                schema: "Football",
                columns: table => new
                {
                    PlayerTeamMembershipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamSeasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JerseyNumber = table.Column<byte>(type: "tinyint", nullable: true),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    IsCaptain = table.Column<bool>(type: "bit", nullable: false),
                    IsLoan = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerTeamMemberships", x => x.PlayerTeamMembershipId);
                    table.CheckConstraint("CK_PlayerTeamMemberships_DateRange", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_PlayerTeamMemberships_JerseyNumber", "[JerseyNumber] IS NULL OR [JerseyNumber] BETWEEN 1 AND 99");
                    table.ForeignKey(
                        name: "FK_PlayerTeamMemberships_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalSchema: "Football",
                        principalTable: "Players",
                        principalColumn: "PlayerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerTeamMemberships_TeamSeasons_TeamSeasonId",
                        column: x => x.TeamSeasonId,
                        principalSchema: "Club",
                        principalTable: "TeamSeasons",
                        principalColumn: "TeamSeasonId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianPlayerLinks_PlayerId",
                schema: "Person",
                table: "GuardianPlayerLinks",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "UX_GuardianPlayerLinks_Guardian_Player",
                schema: "Person",
                table: "GuardianPlayerLinks",
                columns: new[] { "GuardianPersonId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerPrivacyConsents_GrantedByPersonId",
                schema: "Person",
                table: "PlayerPrivacyConsents",
                column: "GrantedByPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerPrivacyConsents_Player_ConsentType",
                schema: "Person",
                table: "PlayerPrivacyConsents",
                columns: new[] { "PlayerId", "ConsentType" });

            migrationBuilder.CreateIndex(
                name: "IX_Players_PrimaryPositionId",
                schema: "Football",
                table: "Players",
                column: "PrimaryPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_Players_SecondaryPositionId",
                schema: "Football",
                table: "Players",
                column: "SecondaryPositionId");

            migrationBuilder.CreateIndex(
                name: "UX_Players_PersonId",
                schema: "Football",
                table: "Players",
                column: "PersonId",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_PlayerTeamMemberships_Player_TeamSeason",
                schema: "Football",
                table: "PlayerTeamMemberships",
                columns: new[] { "PlayerId", "TeamSeasonId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_PlayerTeamMemberships_TeamSeason_JerseyNumber_Active",
                schema: "Football",
                table: "PlayerTeamMemberships",
                columns: new[] { "TeamSeasonId", "JerseyNumber" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [EndDate] IS NULL AND [JerseyNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Positions_Code",
                schema: "Football",
                table: "Positions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Positions_Name",
                schema: "Football",
                table: "Positions",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GuardianPlayerLinks",
                schema: "Person");

            migrationBuilder.DropTable(
                name: "PlayerPrivacyConsents",
                schema: "Person");

            migrationBuilder.DropTable(
                name: "PlayerTeamMemberships",
                schema: "Football");

            migrationBuilder.DropTable(
                name: "Players",
                schema: "Football");

            migrationBuilder.DropTable(
                name: "Positions",
                schema: "Football");
        }
    }
}
