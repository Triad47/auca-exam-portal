using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AucaExamPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddResultChainCheckpoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ResultChainCheckpoints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    EntryCount = table.Column<int>(type: "int", nullable: false),
                    LastHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResultChainCheckpoints", x => x.Id);
                });

            migrationBuilder.Sql("""
                INSERT INTO [ResultChainCheckpoints] ([Id], [EntryCount], [LastHash])
                SELECT 1, COUNT(*), COALESCE(
                    (SELECT TOP (1) [Hash] FROM [ResultEntries] ORDER BY [Id] DESC),
                    REPLICATE(N'0', 64))
                FROM [ResultEntries];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ResultChainCheckpoints");
        }
    }
}
