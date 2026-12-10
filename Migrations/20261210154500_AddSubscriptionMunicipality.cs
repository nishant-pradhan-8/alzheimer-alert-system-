using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using alzheimer_alert_system.Data;

#nullable disable

namespace alzheimer_alert_system.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210154500_AddSubscriptionMunicipality")]
public partial class AddSubscriptionMunicipality : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // add column + new unique index before dropping old — MySQL FK on VolunteerId needs a covering index
        migrationBuilder.AddColumn<string>(
            name: "Municipality",
            table: "AlertSubscriptions",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_AlertSubscriptions_VolunteerId_Area_Municipality",
            table: "AlertSubscriptions",
            columns: new[] { "VolunteerId", "Area", "Municipality" },
            unique: true);

        migrationBuilder.DropIndex(
            name: "IX_AlertSubscriptions_VolunteerId_Area",
            table: "AlertSubscriptions");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_AlertSubscriptions_VolunteerId_Area",
            table: "AlertSubscriptions",
            columns: new[] { "VolunteerId", "Area" },
            unique: true);

        migrationBuilder.DropIndex(
            name: "IX_AlertSubscriptions_VolunteerId_Area_Municipality",
            table: "AlertSubscriptions");

        migrationBuilder.DropColumn(
            name: "Municipality",
            table: "AlertSubscriptions");
    }
}
