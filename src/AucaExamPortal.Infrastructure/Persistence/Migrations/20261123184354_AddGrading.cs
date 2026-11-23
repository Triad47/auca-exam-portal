using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AucaExamPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GradingSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamSessionId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    StudentId = table.Column<string>(type: "text", nullable: false),
                    AnswersJson = table.Column<string>(type: "text", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradingSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradingSubmissions_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GradingSubmissions_ExamPapers_Id",
                        column: x => x.Id,
                        principalTable: "ExamPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestionGrade",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GradingSubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaperQuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    MaxScore = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Score = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    Feedback = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RubricScoresJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionGrade", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionGrade_GradingSubmissions_GradingSubmissionId",
                        column: x => x.GradingSubmissionId,
                        principalTable: "GradingSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GradingSubmissions_CourseId_RecordedAt_SubmittedAt",
                table: "GradingSubmissions",
                columns: new[] { "CourseId", "RecordedAt", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GradingSubmissions_ExamSessionId",
                table: "GradingSubmissions",
                column: "ExamSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_GradingSubmissions_StudentId",
                table: "GradingSubmissions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionGrade_GradingSubmissionId_PaperQuestionId",
                table: "QuestionGrade",
                columns: new[] { "GradingSubmissionId", "PaperQuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestionGrade_Score",
                table: "QuestionGrade",
                column: "Score");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionGrade");

            migrationBuilder.DropTable(
                name: "GradingSubmissions");
        }
    }
}
