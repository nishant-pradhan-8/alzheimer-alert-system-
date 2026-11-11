using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using alzheimer_alert_system.Data;

#nullable disable

namespace alzheimer_alert_system.Migrations;

/// <inheritdoc />
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261110143000_AddHierarchicalLocations")]
public partial class AddHierarchicalLocations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Province",
            table: "AspNetUsers",
            type: "varchar(100)",
            maxLength: 100,
            nullable: true)
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "Municipality",
            table: "AspNetUsers",
            type: "varchar(100)",
            maxLength: 100,
            nullable: true)
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "LastSeenProvince",
            table: "MissingCases",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Bagmati")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "LastSeenDistrict",
            table: "MissingCases",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "LastSeenMunicipality",
            table: "MissingCases",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AlterColumn<string>(
            name: "LastSeenLocation",
            table: "MissingCases",
            type: "varchar(300)",
            maxLength: 300,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "Province",
            table: "Sightings",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Bagmati")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "District",
            table: "Sightings",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "Municipality",
            table: "Sightings",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AlterColumn<string>(
            name: "Location",
            table: "Sightings",
            type: "varchar(300)",
            maxLength: 300,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "Province",
            table: "FoundReports",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Bagmati")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "District",
            table: "FoundReports",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<string>(
            name: "Municipality",
            table: "FoundReports",
            type: "varchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Kathmandu")
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AlterColumn<string>(
            name: "Location",
            table: "FoundReports",
            type: "varchar(300)",
            maxLength: 300,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");

        // Best-effort backfill for demo users that already have Area = Kathmandu/Lalitpur.
        migrationBuilder.Sql(
            """
            UPDATE AspNetUsers
            SET Province = 'Bagmati', Municipality = 'Kathmandu'
            WHERE Area IS NOT NULL AND TRIM(Area) <> '' AND Province IS NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Province", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "Municipality", table: "AspNetUsers");

        migrationBuilder.DropColumn(name: "LastSeenProvince", table: "MissingCases");
        migrationBuilder.DropColumn(name: "LastSeenDistrict", table: "MissingCases");
        migrationBuilder.DropColumn(name: "LastSeenMunicipality", table: "MissingCases");

        migrationBuilder.AlterColumn<string>(
            name: "LastSeenLocation",
            table: "MissingCases",
            type: "varchar(300)",
            maxLength: 300,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300,
            oldNullable: true)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.DropColumn(name: "Province", table: "Sightings");
        migrationBuilder.DropColumn(name: "District", table: "Sightings");
        migrationBuilder.DropColumn(name: "Municipality", table: "Sightings");

        migrationBuilder.AlterColumn<string>(
            name: "Location",
            table: "Sightings",
            type: "varchar(300)",
            maxLength: 300,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300,
            oldNullable: true)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.DropColumn(name: "Province", table: "FoundReports");
        migrationBuilder.DropColumn(name: "District", table: "FoundReports");
        migrationBuilder.DropColumn(name: "Municipality", table: "FoundReports");

        migrationBuilder.AlterColumn<string>(
            name: "Location",
            table: "FoundReports",
            type: "varchar(300)",
            maxLength: 300,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "varchar(300)",
            oldMaxLength: 300,
            oldNullable: true)
            .Annotation("MySql:CharSet", "utf8mb4")
            .OldAnnotation("MySql:CharSet", "utf8mb4");
    }
}
