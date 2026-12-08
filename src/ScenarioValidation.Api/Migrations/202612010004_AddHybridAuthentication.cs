using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScenarioValidation.Api.Migrations;

[DbContext(typeof(Services.TrainingPlatformDbContext))]
[Migration("202612010004_AddHybridAuthentication")]
public partial class AddHybridAuthentication : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "UserIdentities", columns: table => new
        {
            IdentityId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            UserId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            Provider = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
            Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_UserIdentities", x => x.IdentityId); table.ForeignKey("FK_UserIdentities_Users_UserId", x => x.UserId, "Users", "UserId", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateTable(name: "LocalCredentials", columns: table => new
        {
            IdentityId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            Username = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            PasswordHash = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
            PasswordChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            MfaState = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_LocalCredentials", x => x.IdentityId); table.ForeignKey("FK_LocalCredentials_UserIdentities_IdentityId", x => x.IdentityId, "UserIdentities", "IdentityId", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex(name: "IX_UserIdentities_Provider_Subject", table: "UserIdentities", columns: new[] { "Provider", "Subject" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_LocalCredentials_Username", table: "LocalCredentials", column: "Username", unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) { migrationBuilder.DropTable("LocalCredentials"); migrationBuilder.DropTable("UserIdentities"); }
}
