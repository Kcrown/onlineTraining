using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612060006_AddCompletedSessionReport")]
public partial class AddCompletedSessionReport : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CompletedReportJson",
            table: "TrainingSessions",
            type: "nvarchar(max)",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CompletedReportJson", table: "TrainingSessions");
    }
}
