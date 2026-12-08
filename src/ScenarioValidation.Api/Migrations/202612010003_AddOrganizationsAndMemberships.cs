using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612010003_AddOrganizationsAndMemberships")]
public partial class AddOrganizationsAndMemberships : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "Organizations", columns: table => new
        {
            OrganizationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Organizations", x => x.OrganizationId));
        migrationBuilder.CreateTable(name: "Users", columns: table => new
        {
            UserId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            ExternalSubjectId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
            DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
            Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Users", x => x.UserId));
        migrationBuilder.CreateTable(name: "OrganizationInvitations", columns: table => new
        {
            InvitationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), OrganizationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false), TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
            ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false), Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_OrganizationInvitations", x => x.InvitationId); table.ForeignKey("FK_OrganizationInvitations_Organizations_OrganizationId", x => x.OrganizationId, "Organizations", "OrganizationId", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateTable(name: "OrganizationMemberships", columns: table => new
        {
            MembershipId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), OrganizationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            UserId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_OrganizationMemberships", x => x.MembershipId); table.ForeignKey("FK_OrganizationMemberships_Organizations_OrganizationId", x => x.OrganizationId, "Organizations", "OrganizationId", onDelete: ReferentialAction.Restrict); table.ForeignKey("FK_OrganizationMemberships_Users_UserId", x => x.UserId, "Users", "UserId", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateTable(name: "InvitationRoles", columns: table => new { InvitationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), Role = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false) }, constraints: table => { table.PrimaryKey("PK_InvitationRoles", x => new { x.InvitationId, x.Role }); table.ForeignKey("FK_InvitationRoles_OrganizationInvitations_InvitationId", x => x.InvitationId, "OrganizationInvitations", "InvitationId", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateTable(name: "MembershipRoles", columns: table => new { MembershipId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), Role = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false) }, constraints: table => { table.PrimaryKey("PK_MembershipRoles", x => new { x.MembershipId, x.Role }); table.ForeignKey("FK_MembershipRoles_OrganizationMemberships_MembershipId", x => x.MembershipId, "OrganizationMemberships", "MembershipId", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex(name: "IX_OrganizationInvitations_OrganizationId_Email_Status", table: "OrganizationInvitations", columns: new[] { "OrganizationId", "Email", "Status" });
        migrationBuilder.CreateIndex(name: "IX_OrganizationMemberships_OrganizationId_UserId", table: "OrganizationMemberships", columns: new[] { "OrganizationId", "UserId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_OrganizationMemberships_UserId", table: "OrganizationMemberships", column: "UserId");
        migrationBuilder.CreateIndex(name: "IX_Users_ExternalSubjectId", table: "Users", column: "ExternalSubjectId", unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("InvitationRoles"); migrationBuilder.DropTable("MembershipRoles"); migrationBuilder.DropTable("OrganizationInvitations"); migrationBuilder.DropTable("OrganizationMemberships"); migrationBuilder.DropTable("Organizations"); migrationBuilder.DropTable("Users");
    }
}
