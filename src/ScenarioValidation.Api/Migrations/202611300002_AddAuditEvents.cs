using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202611300002_AddAuditEvents")]
public partial class AddAuditEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "AuditEvents", columns: table => new
        {
            EventId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            OrganizationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            ActorUserId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            Action = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
            ResourceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            ResourceId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            Outcome = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_AuditEvents", x => x.EventId));

        migrationBuilder.CreateIndex(name: "IX_AuditEvents_OrganizationId_OccurredAtUtc", table: "AuditEvents", columns: new[] { "OrganizationId", "OccurredAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "AuditEvents");
}
