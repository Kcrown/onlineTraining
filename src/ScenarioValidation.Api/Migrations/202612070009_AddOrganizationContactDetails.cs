using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612070009_AddOrganizationContactDetails")]
public partial class AddOrganizationContactDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "ContactEmail", table: "Organizations", type: "nvarchar(320)", maxLength: 320, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ContactPhone", table: "Organizations", type: "nvarchar(80)", maxLength: 80, nullable: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ContactEmail", table: "Organizations");
        migrationBuilder.DropColumn(name: "ContactPhone", table: "Organizations");
    }
}
