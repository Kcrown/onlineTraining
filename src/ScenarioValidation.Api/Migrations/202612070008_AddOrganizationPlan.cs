using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612070008_AddOrganizationPlan")]
public partial class AddOrganizationPlan : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Plan",
            table: "Organizations",
            type: "nvarchar(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "Pro");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "Plan", table: "Organizations");
}
