using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AucaExamPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExamIntegrityPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExamSessionId = table.Column<int>(type: "integer", nullable: false),
                    PresetLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RandomizeQuestions = table.Column<bool>(type: "boolean", nullable: false),
                    BlockCopyPaste = table.Column<bool>(type: "boolean", nullable: false),
                    TrackTabSwitches = table.Column<bool>(type: "boolean", nullable: false),
                    MaxTabSwitchesAllowed = table.Column<int>(type: "integer", nullable: true),
                    EnforceFullscreen = table.Column<bool>(type: "boolean", nullable: false),
                    ShowWatermark = table.Column<bool>(type: "boolean", nullable: false),
                    RequireIpMatch = table.Column<bool>(type: "boolean", nullable: false),
                    AllowedIpRange = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamIntegrityPolicies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamIntegrityPolicies_ExamSessions_ExamSessionId",
                        column: x => x.ExamSessionId,
                        principalTable: "ExamSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IntegrityEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExamSessionId = table.Column<int>(type: "integer", nullable: false),
                    StudentId = table.Column<string>(type: "text", nullable: false),
                    AttemptId = table.Column<int>(type: "integer", nullable: false),
                    EventType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Details = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reviewed = table.Column<bool>(type: "boolean", nullable: false),
                    ReviewedById = table.Column<string>(type: "text", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrityEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntegrityEvents_AspNetUsers_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegrityEvents_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegrityEvents_Attempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "Attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegrityEvents_ExamSessions_ExamSessionId",
                        column: x => x.ExamSessionId,
                        principalTable: "ExamSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExamIntegrityPolicies_ExamSessionId",
                table: "ExamIntegrityPolicies",
                column: "ExamSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityEvents_AttemptId_Timestamp",
                table: "IntegrityEvents",
                columns: new[] { "AttemptId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityEvents_ExamSessionId_Timestamp",
                table: "IntegrityEvents",
                columns: new[] { "ExamSessionId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityEvents_Reviewed",
                table: "IntegrityEvents",
                column: "Reviewed");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityEvents_ReviewedById",
                table: "IntegrityEvents",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityEvents_StudentId",
                table: "IntegrityEvents",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExamIntegrityPolicies");

            migrationBuilder.DropTable(
                name: "IntegrityEvents");
        }
    }
}
