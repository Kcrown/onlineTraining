using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202611300001_InitialSqlServerStorage")]
public partial class InitialSqlServerStorage : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "PublishedScenarios", columns: table => new
        {
            Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            ScenarioId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
            Version = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
            PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            DefinitionJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_PublishedScenarios", x => x.Id));

        migrationBuilder.CreateTable(name: "ScenarioDrafts", columns: table => new
        {
            DraftId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            DefinitionJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_ScenarioDrafts", x => x.DraftId));

        migrationBuilder.CreateTable(name: "TrainingSessions", columns: table => new
        {
            SessionId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            TraineeId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            OrganizationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            CurrentStateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Attempt = table.Column<int>(type: "int", nullable: false),
            Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            LatestScore = table.Column<int>(type: "int", nullable: true),
            Feedback = table.Column<string>(type: "nvarchar(max)", nullable: true),
            DefinitionJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
            LatestAssessmentJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
            InteractionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
            CustomerMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
            TrainerReviewJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_TrainingSessions", x => x.SessionId));

        migrationBuilder.CreateIndex(name: "IX_PublishedScenarios_ScenarioId_Version", table: "PublishedScenarios", columns: new[] { "ScenarioId", "Version" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_TrainingSessions_OrganizationId_Status", table: "TrainingSessions", columns: new[] { "OrganizationId", "Status" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "PublishedScenarios");
        migrationBuilder.DropTable(name: "ScenarioDrafts");
        migrationBuilder.DropTable(name: "TrainingSessions");
    }
}
