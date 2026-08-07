using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterSanCarlos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMfaChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MfaChallenges",
                schema: "Security",
                columns: table => new
                {
                    MfaChallengeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChallengeType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    ChallengeKeyHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false),
                    RememberMe = table.Column<bool>(type: "bit", nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DeviceFingerprintHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    UserAgentHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    IpAddressMasked = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    RiskScore = table.Column<int>(type: "int", nullable: false),
                    FailedAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    MaximumAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 5),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaChallenges", x => x.MfaChallengeId);
                    table.CheckConstraint("CK_MfaChallenges_Expiration", "[ExpiresAtUtc] > [CreatedAtUtc]");
                    table.CheckConstraint("CK_MfaChallenges_FailedAttempts", "[FailedAttempts] >= 0");
                    table.CheckConstraint("CK_MfaChallenges_MaximumAttempts", "[MaximumAttempts] BETWEEN 1 AND 10");
                    table.CheckConstraint("CK_MfaChallenges_RiskScore", "[RiskScore] >= 0 AND [RiskScore] <= 100");
                    table.ForeignKey(
                        name: "FK_MfaChallenges_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "Security",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MfaChallenges_CorrelationId",
                schema: "Security",
                table: "MfaChallenges",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_MfaChallenges_User_ExpiresAtUtc",
                schema: "Security",
                table: "MfaChallenges",
                columns: new[] { "UserId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_MfaChallenges_ChallengeKeyHash",
                schema: "Security",
                table: "MfaChallenges",
                column: "ChallengeKeyHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MfaChallenges",
                schema: "Security");
        }
    }
}
