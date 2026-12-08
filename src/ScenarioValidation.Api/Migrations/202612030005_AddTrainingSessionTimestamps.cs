using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612030005_AddTrainingSessionTimestamps")]
public partial class AddTrainingSessionTimestamps : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(name: "StartedAtUtc", table: "TrainingSessions", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "CompletedAtUtc", table: "TrainingSessions", type: "datetimeoffset", nullable: true);
        migrationBuilder.CreateIndex(name: "IX_TrainingSessions_OrganizationId_StartedAtUtc", table: "TrainingSessions", columns: new[] { "OrganizationId", "StartedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_TrainingSessions_OrganizationId_StartedAtUtc", table: "TrainingSessions");
        migrationBuilder.DropColumn(name: "StartedAtUtc", table: "TrainingSessions");
        migrationBuilder.DropColumn(name: "CompletedAtUtc", table: "TrainingSessions");
    }
}
