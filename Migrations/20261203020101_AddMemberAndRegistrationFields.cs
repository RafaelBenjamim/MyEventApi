using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEventApi.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberAndRegistrationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Registrations",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FoodAllergies",
                table: "Registrations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstagramUser",
                table: "Registrations",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FiorellaMembers",
                columns: table => new
                {
                    Phone = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiorellaMembers", x => x.Phone);
                    table.CheckConstraint("CK_FiorellaMembers_Phone_DigitsOnly", "\"Phone\" ~ '^[0-9]+$'");
                });

            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT
                        "Id",
                        ROW_NUMBER() OVER (
                            PARTITION BY "EventId", regexp_replace("Phone", '[^0-9]', '', 'g')
                            ORDER BY CASE WHEN "Status" = 1 THEN 0 ELSE 1 END, "CreatedAt", "Id"
                        ) AS duplicate_number
                    FROM "Registrations"
                    WHERE "Status" <> 2
                )
                DELETE FROM "Registrations" AS registration
                USING ranked
                WHERE registration."Id" = ranked."Id"
                  AND ranked.duplicate_number > 1;

                UPDATE "Registrations"
                SET "Phone" = regexp_replace("Phone", '[^0-9]', '', 'g')
                WHERE "Phone" <> regexp_replace("Phone", '[^0-9]', '', 'g');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_EventId_Phone_Active",
                table: "Registrations",
                columns: new[] { "EventId", "Phone" },
                unique: true,
                filter: "\"Status\" <> 2");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FiorellaMembers");

            migrationBuilder.DropIndex(
                name: "IX_Registrations_EventId_Phone_Active",
                table: "Registrations");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Registrations");

            migrationBuilder.DropColumn(
                name: "FoodAllergies",
                table: "Registrations");

            migrationBuilder.DropColumn(
                name: "InstagramUser",
                table: "Registrations");
        }
    }
}
